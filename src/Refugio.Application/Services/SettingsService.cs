using Refugio.Application.Commands;
using Refugio.Application.Contracts;
using Refugio.Application.Mapping;
using Refugio.Domain.Common;
using Refugio.Domain.Entities;
using Refugio.Domain.Repositories;

namespace Refugio.Application.Services;

public interface ISettingsService
{
    Task<ShelterSettingsDto> GetOrCreateAsync();
    Task<ShelterSettingsDto> UpdateAsync(UpdateSettings command);
    Task<bool> SetLogoAsync(string logoUrl);
}

public class SettingsService(ISettingsRepository settings, IUnitOfWork unitOfWork) : ISettingsService
{
    public async Task<ShelterSettingsDto> GetOrCreateAsync()
        => (await LoadOrCreateAsync()).ToDto();

    public async Task<ShelterSettingsDto> UpdateAsync(UpdateSettings command)
    {
        var current = await LoadOrCreateAsync();
        current.Update(command.Name, command.Phrase);
        await unitOfWork.SaveChangesAsync();
        return current.ToDto();
    }

    public async Task<bool> SetLogoAsync(string logoUrl)
    {
        var current = await LoadOrCreateAsync();
        current.SetLogo(logoUrl);
        await unitOfWork.SaveChangesAsync();
        return true;
    }

    private async Task<ShelterSettings> LoadOrCreateAsync()
    {
        var current = await settings.GetAsync();
        if (current is null)
        {
            current = ShelterSettings.CreateDefault();
            settings.Add(current);
            await unitOfWork.SaveChangesAsync();
        }
        return current;
    }
}
