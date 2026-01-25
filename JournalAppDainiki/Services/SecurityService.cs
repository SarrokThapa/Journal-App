using JournalAppDainiki.Data.Repositories;
using BCrypt.Net;

namespace JournalAppDainiki.Services
{
    public class SecurityService
    {
        private readonly ISettingsRepository _settingsRepo;
        private bool _isAuthenticated = false;

        public SecurityService(ISettingsRepository settingsRepo)
        {
            _settingsRepo = settingsRepo;
        }

        public bool IsAuthenticated => _isAuthenticated;

        // Check if security is enabled
        public async Task<bool> IsSecurityEnabledAsync()
        {
            var settings = await _settingsRepo.GetSettingsAsync();
            return settings?.IsPasswordProtected ?? false;
        }

        // Set up password protection
        public async Task<bool> SetPasswordAsync(string password)
        {
            if (string.IsNullOrWhiteSpace(password))
                return false;

            var settings = await _settingsRepo.GetSettingsAsync();
            if (settings == null)
                return false;

            // Hash the password using BCrypt
            settings.PasswordHash = BCrypt.Net.BCrypt.HashPassword(password);
            settings.PinHash = null; // Clear PIN if password is set
            settings.IsPasswordProtected = true;

            await _settingsRepo.UpdateSettingsAsync(settings);
            return true;
        }

        // Set up PIN protection
        public async Task<bool> SetPinAsync(string pin)
        {
            if (string.IsNullOrWhiteSpace(pin) || pin.Length != 4 || !pin.All(char.IsDigit))
                return false;

            var settings = await _settingsRepo.GetSettingsAsync();
            if (settings == null)
                return false;

            // Hash the PIN using BCrypt
            settings.PinHash = BCrypt.Net.BCrypt.HashPassword(pin);
            settings.PasswordHash = null; // Clear password if PIN is set
            settings.IsPasswordProtected = true;

            await _settingsRepo.UpdateSettingsAsync(settings);
            return true;
        }

        // Verify password
        public async Task<bool> VerifyPasswordAsync(string password)
        {
            if (string.IsNullOrWhiteSpace(password))
                return false;

            var settings = await _settingsRepo.GetSettingsAsync();
            if (settings?.PasswordHash == null)
                return false;

            var isValid = BCrypt.Net.BCrypt.Verify(password, settings.PasswordHash);
            if (isValid)
            {
                _isAuthenticated = true;
            }
            return isValid;
        }

        // Verify PIN
        public async Task<bool> VerifyPinAsync(string pin)
        {
            if (string.IsNullOrWhiteSpace(pin))
                return false;

            var settings = await _settingsRepo.GetSettingsAsync();
            if (settings?.PinHash == null)
                return false;

            var isValid = BCrypt.Net.BCrypt.Verify(pin, settings.PinHash);
            if (isValid)
            {
                _isAuthenticated = true;
            }
            return isValid;
        }

        // Change password
        public async Task<bool> ChangePasswordAsync(string oldPassword, string newPassword)
        {
            // Verify old password first
            if (!await VerifyPasswordAsync(oldPassword))
                return false;

            return await SetPasswordAsync(newPassword);
        }

        // Change PIN
        public async Task<bool> ChangePinAsync(string oldPin, string newPin)
        {
            // Verify old PIN first
            if (!await VerifyPinAsync(oldPin))
                return false;

            return await SetPinAsync(newPin);
        }

        // Remove security
        public async Task<bool> RemoveSecurityAsync(string passwordOrPin)
        {
            var settings = await _settingsRepo.GetSettingsAsync();
            if (settings == null)
                return false;

            // Verify credentials first
            bool isValid = false;
            if (settings.PasswordHash != null)
            {
                isValid = await VerifyPasswordAsync(passwordOrPin);
            }
            else if (settings.PinHash != null)
            {
                isValid = await VerifyPinAsync(passwordOrPin);
            }

            if (!isValid)
                return false;

            // Remove security
            settings.IsPasswordProtected = false;
            settings.PasswordHash = null;
            settings.PinHash = null;
            await _settingsRepo.UpdateSettingsAsync(settings);

            return true;
        }

        // Logout
        public void Logout()
        {
            _isAuthenticated = false;
        }

        // Check if using password or PIN
        public async Task<SecurityType> GetSecurityTypeAsync()
        {
            var settings = await _settingsRepo.GetSettingsAsync();
            
            if (settings?.PasswordHash != null)
                return SecurityType.Password;
            
            if (settings?.PinHash != null)
                return SecurityType.Pin;
            
            return SecurityType.None;
        }
    }

    public enum SecurityType
    {
        None,
        Password,
        Pin
    }
}