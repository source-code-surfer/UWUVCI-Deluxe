namespace UWUVCI.Application.Ports
{
    public sealed class DialogOptions
    {
        public string Title { get; set; }
        public string Message { get; set; }
    }

    public sealed class DialogResult
    {
        public bool Confirmed { get; set; }
        public string SelectedPath { get; set; }
    }

    public interface IDialogService
    {
        void ShowError(DialogOptions options);
        void ShowWarning(DialogOptions options);
        bool Confirm(DialogOptions options);
        DialogResult ShowOpenFileDialog(DialogOptions options);
        DialogResult ShowFolderPicker(DialogOptions options);
    }
}
