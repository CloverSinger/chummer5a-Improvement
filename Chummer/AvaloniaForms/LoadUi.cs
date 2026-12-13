namespace Chummer.AvaloniaForms;

public interface ILoadProgress
{
    void Reset(int maximum);
    void Step(string name);
}

public enum PromptResult
{
    Ok,
    Yes,
    No,
    Cancel
}