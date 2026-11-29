using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Gandia.AI.Sieve;

namespace Gandia.UI.ViewModels;

/// <summary>
/// ViewModel выдвижной панели ИИ-ассистента (сайдбар).
/// Поддерживает стриминг ответов от NoAuth-узла через AiSievePipeline.
/// </summary>
public partial class AiAssistantViewModel : ObservableObject
{
    private readonly AiSievePipeline _sievePipeline;

    [ObservableProperty]
    private string _prompt = string.Empty;

    [ObservableProperty]
    private string _response = string.Empty;

    [ObservableProperty]
    private bool _isStreaming;

    [ObservableProperty]
    private string _contextUrl = string.Empty;

    [ObservableProperty]
    private string _mode = "summary";

    public ObservableCollection<ChatMessage> Messages { get; } = new();

    public AiAssistantViewModel(AiSievePipeline sievePipeline)
    {
        _sievePipeline = sievePipeline;
    }

    [RelayCommand]
    private async Task SendAsync()
    {
        if (string.IsNullOrWhiteSpace(Prompt))
            return;

        var userMsg = new ChatMessage { Text = Prompt, IsUser = true, Timestamp = DateTimeOffset.Now };
        Messages.Add(userMsg);

        var userPrompt = Prompt;
        Prompt = string.Empty;
        IsStreaming = true;

        try
        {
            var botMsg = new ChatMessage { Text = string.Empty, IsUser = false, Timestamp = DateTimeOffset.Now };
            Messages.Add(botMsg);

            await foreach (var chunk in _sievePipeline.StreamAiAssistantAsync(userPrompt, ContextUrl, Mode))
            {
                botMsg.Text += chunk;
                // Настоящая реализация будет вызывать UI refresh через Avalonia Dispatcher
                Response = botMsg.Text;
            }
        }
        catch (Exception ex)
        {
            Response = $"[Ошибка ИИ: {ex.Message}]";
        }
        finally
        {
            IsStreaming = false;
        }
    }

    [RelayCommand]
    private void Clear()
    {
        Messages.Clear();
        Response = string.Empty;
    }
}

public sealed class ChatMessage
{
    public required string Text { get; set; }
    public required bool IsUser { get; set; }
    public required DateTimeOffset Timestamp { get; set; }
}