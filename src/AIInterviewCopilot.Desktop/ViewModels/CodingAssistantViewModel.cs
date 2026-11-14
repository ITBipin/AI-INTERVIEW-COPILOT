using System.Windows.Input;

namespace AIInterviewCopilot.Desktop.ViewModels;

public class CodingAssistantViewModel : ViewModelBase
{
    private string _problemPrompt = "Write a high-performance C# method to detect whether an array of integers contains a pair that sums to a target, and explain time/space complexity.";
    private string _selectedLanguage = "C#";
    private string _generatedCode = "";
    private string _complexityExplanation = "";
    private string _unitTests = "";
    private bool _isGenerating;

    public CodingAssistantViewModel()
    {
        GenerateCodeCommand = new AsyncRelayCommand(GenerateCodeAsync, () => !string.IsNullOrWhiteSpace(ProblemPrompt) && !IsGenerating);
    }

    public string ProblemPrompt
    {
        get => _problemPrompt;
        set => SetProperty(ref _problemPrompt, value);
    }

    public string SelectedLanguage
    {
        get => _selectedLanguage;
        set => SetProperty(ref _selectedLanguage, value);
    }

    public string GeneratedCode
    {
        get => _generatedCode;
        set => SetProperty(ref _generatedCode, value);
    }

    public string ComplexityExplanation
    {
        get => _complexityExplanation;
        set => SetProperty(ref _complexityExplanation, value);
    }

    public string UnitTests
    {
        get => _unitTests;
        set => SetProperty(ref _unitTests, value);
    }

    public bool IsGenerating
    {
        get => _isGenerating;
        set => SetProperty(ref _isGenerating, value);
    }

    public ICommand GenerateCodeCommand { get; }

    public async Task GenerateCodeAsync()
    {
        IsGenerating = true;
        try
        {
            await Task.Delay(350);
            GeneratedCode = @"public static bool HasTwoSumPair(ReadOnlySpan<int> numbers, int target)
{
    var seen = new HashSet<int>(numbers.Length);
    foreach (var n in numbers)
    {
        int complement = target - n;
        if (seen.Contains(complement))
            return true;
        seen.Add(n);
    }
    return false;
}";
            ComplexityExplanation = "Time Complexity: O(n) linear single pass lookup via hash table.\nSpace Complexity: O(n) auxiliary hash set storage.";
            UnitTests = @"[Fact]
public void HasTwoSumPair_WhenPairExists_ReturnsTrue()
{
    int[] nums = [2, 7, 11, 15];
    bool result = HasTwoSumPair(nums, 9);
    Assert.True(result);
}";
        }
        finally
        {
            IsGenerating = false;
        }
    }
}

