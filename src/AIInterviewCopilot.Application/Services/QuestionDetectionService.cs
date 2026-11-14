using System.Text.RegularExpressions;
using AIInterviewCopilot.Application.Interfaces;
using AIInterviewCopilot.Domain.Entities;
using AIInterviewCopilot.Domain.Enums;
using AIInterviewCopilot.Domain.Events;
using Microsoft.Extensions.Logging;

namespace AIInterviewCopilot.Application.Services;

public class QuestionDetectionService : IQuestionDetectionService, IDisposable
{
    private readonly IInternalEventBus _eventBus;
    private readonly ILogger<QuestionDetectionService> _logger;

    private readonly List<TranscriptSegment> _bufferedSegments = new();
    private readonly HashSet<string> _recentQuestionSignatures = new();
    private readonly object _lock = new();

    private Timer? _silenceTimer;
    private DateTime _lastSegmentReceivedUtc = DateTime.MinValue;
    private Guid _currentSessionId = Guid.Empty;
    private int _sequenceNumber = 0;
    private string? _lastAcceptedQuestion = null;

    public QuestionDetectionMode DetectionMode { get; set; } = QuestionDetectionMode.Balanced;
    public TimeSpan SilenceThreshold { get; set; } = TimeSpan.FromSeconds(2.5);

    public event EventHandler<QuestionDetectedEvent>? OnQuestionDetected;

    public QuestionDetectionService(IInternalEventBus eventBus, ILogger<QuestionDetectionService> logger)
    {
        _eventBus = eventBus;
        _logger = logger;

        _eventBus.Subscribe<TranscriptReceivedEvent>(OnTranscriptReceived);
        _eventBus.Subscribe<SessionStartedEvent>(e =>
        {
            _currentSessionId = e.SessionId;
            Reset();
        });
        _eventBus.Subscribe<SessionStoppedEvent>(_ => Reset());
    }

    private void OnTranscriptReceived(TranscriptReceivedEvent e)
    {
        // Only analyze system audio (Interviewer) for questions by default
        if (e.Source == AudioSourceType.SystemAudio)
        {
            var segment = new TranscriptSegment
            {
                InterviewSessionId = e.SessionId,
                SourceType = e.Source,
                SpeakerLabel = e.SpeakerLabel,
                Text = e.Text,
                IsFinal = e.IsFinal,
                TimestampUtc = e.TimestampUtc
            };
            EnqueueTranscript(segment);
        }
    }

    public void EnqueueTranscript(TranscriptSegment segment)
    {
        ArgumentNullException.ThrowIfNull(segment);
        if (string.IsNullOrWhiteSpace(segment.Text)) return;

        lock (_lock)
        {
            _bufferedSegments.Add(segment);
            _lastSegmentReceivedUtc = DateTime.UtcNow;

            // Adjust threshold by mode
            double thresholdSecs = DetectionMode switch
            {
                QuestionDetectionMode.Conservative => Math.Max(SilenceThreshold.TotalSeconds, 3.5),
                QuestionDetectionMode.Fast => Math.Min(SilenceThreshold.TotalSeconds, 1.8),
                _ => SilenceThreshold.TotalSeconds
            };

            // Reset or schedule silence evaluation timer
            _silenceTimer?.Dispose();
            _silenceTimer = new Timer(
                _ => EvaluateBufferedTranscriptOnSilence(),
                null,
                TimeSpan.FromSeconds(thresholdSecs),
                Timeout.InfiniteTimeSpan);
        }
    }

    private void EvaluateBufferedTranscriptOnSilence()
    {
        lock (_lock)
        {
            if (_bufferedSegments.Count == 0) return;

            // Combine accumulated segments into full text
            var fullText = string.Join(" ", _bufferedSegments.Select(s => s.Text.Trim())).Trim();
            fullText = Regex.Replace(fullText, @"\s+", " ");

            // Determine if the accumulated text is a candidate question
            if (IsCompleteQuestion(fullText, out bool isFollowUp, out double confidence))
            {
                string normalizedSig = NormalizeQuestion(fullText);
                if (!_recentQuestionSignatures.Contains(normalizedSig))
                {
                    _recentQuestionSignatures.Add(normalizedSig);
                    _sequenceNumber++;
                    var questionId = Guid.NewGuid();

                    _logger.LogInformation("Smart question detected [Seq={Seq}, Conf={Conf:F2}, FollowUp={IsFollowUp}]: {Question}",
                        _sequenceNumber, confidence, isFollowUp, fullText);

                    var detectedEvent = new QuestionDetectedEvent(
                        _currentSessionId != Guid.Empty ? _currentSessionId : Guid.NewGuid(),
                        questionId,
                        fullText,
                        isFollowUp,
                        _sequenceNumber,
                        DateTime.UtcNow);

                    _lastAcceptedQuestion = fullText;
                    _bufferedSegments.Clear();

                    OnQuestionDetected?.Invoke(this, detectedEvent);
                    _eventBus.Publish(detectedEvent);
                }
                else
                {
                    _logger.LogDebug("Suppressed duplicate question: {Question}", fullText);
                    _bufferedSegments.Clear();
                }
            }
            else
            {
                // Incomplete thought or ordinary statement (e.g. "Let's move on" or "Okay wait")
                if (IsDiscursiveStatement(fullText))
                {
                    _logger.LogDebug("Discarded ordinary non-question statement: {Statement}", fullText);
                    _bufferedSegments.Clear();
                }
                else
                {
                    // Retain buffered segments in case interviewer continues speaking after pause
                    _logger.LogDebug("Buffered text appears incomplete, awaiting continuation: {Text}", fullText);
                }
            }
        }
    }

    public bool IsCompleteQuestion(string text, out bool isFollowUp, out double confidence)
    {
        isFollowUp = false;
        confidence = 0.5;

        if (string.IsNullOrWhiteSpace(text) || text.Length < 10)
        {
            return false;
        }

        // Ordinary statements check
        if (IsDiscursiveStatement(text))
        {
            return false;
        }

        bool endsWithQuestionMark = text.EndsWith('?');

        // Question starters regex
        var questionStarterRegex = new Regex(@"^(can you|could you|would you|how (do|would|can|did|are|will)|what (is|are|happens|would|do|did)|why (did|do|is|would)|explain|describe|tell me about|walk me through|suppose|assume|consider|in what way|which (one|pattern|approach)|have you ever)", RegexOptions.IgnoreCase);

        // Conditional / Scenario question pattern (e.g., "Suppose payment fails... how will you handle?")
        var scenarioRegex = new Regex(@"(suppose|imagine|if|assuming).+(how (would|do|can|will)|what (would|will|should)|what happens)", RegexOptions.IgnoreCase);

        // Follow-up question patterns
        var followUpRegex = new Regex(@"^(and what|what about|and why|how about|what if|why that|what happens if|in that case|and if)", RegexOptions.IgnoreCase);

        if (followUpRegex.IsMatch(text))
        {
            isFollowUp = true;
            confidence = 0.85;
            return true;
        }

        if (scenarioRegex.IsMatch(text))
        {
            confidence = 0.95;
            return true;
        }

        if (questionStarterRegex.IsMatch(text))
        {
            // If it starts with question words, check that it doesn't end on an incomplete dangling conjunction
            if (EndsWithIncompleteConjunction(text))
            {
                return false;
            }
            confidence = endsWithQuestionMark ? 0.98 : 0.88;
            return true;
        }

        if (endsWithQuestionMark)
        {
            confidence = 0.80;
            return true;
        }

        return false;
    }

    private static bool IsDiscursiveStatement(string text)
    {
        var lower = text.Trim().ToLowerInvariant();
        string[] statements =
        {
            "hello", "hi", "good morning", "good afternoon", "thank you", "thanks",
            "okay", "ok", "got it", "i see", "let's move on", "moving forward",
            "great", "sounds good", "next topic", "welcome to the interview",
            "can you hear me", "am i audible", "let's start"
        };

        foreach (var s in statements)
        {
            if (lower == s || lower == s + ".")
            {
                return true;
            }
        }

        return false;
    }

    private static bool EndsWithIncompleteConjunction(string text)
    {
        var trimmed = text.TrimEnd('.', ',', ' ', '\t').ToLowerInvariant();
        return trimmed.EndsWith(" and") ||
               trimmed.EndsWith(" but") ||
               trimmed.EndsWith(" or") ||
               trimmed.EndsWith(" because") ||
               trimmed.EndsWith(" so") ||
               trimmed.EndsWith(" that") ||
               trimmed.EndsWith(" when") ||
               trimmed.EndsWith(" where");
    }

    private static string NormalizeQuestion(string text)
    {
        var clean = Regex.Replace(text.ToLowerInvariant(), @"[^\w\s]", "");
        return Regex.Replace(clean, @"\s+", " ").Trim();
    }

    public void Reset()
    {
        lock (_lock)
        {
            _silenceTimer?.Dispose();
            _silenceTimer = null;
            _bufferedSegments.Clear();
            _recentQuestionSignatures.Clear();
            _sequenceNumber = 0;
            _lastAcceptedQuestion = null;
        }
    }

    public void Dispose()
    {
        Reset();
    }
}

