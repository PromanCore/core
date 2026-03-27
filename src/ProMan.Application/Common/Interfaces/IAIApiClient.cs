using ProMan.Application.Common.Models.AI;

namespace ProMan.Application.Common.Interfaces;

public interface IAIApiClient
{
    Task<AIApiResponse> SendPromptAsync(string prompt, string expectedResponseFormat);
    Task<bool> IsAvailableAsync();
}
