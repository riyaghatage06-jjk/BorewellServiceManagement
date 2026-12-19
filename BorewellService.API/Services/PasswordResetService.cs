
using System.Collections.Concurrent;

namespace BorewellService.API.Services
{
    public class PasswordResetService
    {
        private readonly ConcurrentDictionary<string, OtpEntry> _otps = new();

        public void StoreOtp(string email, string otp)
        {
            _otps[email.ToLowerInvariant()] = new OtpEntry
            {
                Otp = otp,
                ExpiresAt = DateTime.UtcNow.AddMinutes(5)
            };
        }

        public bool VerifyOtp(string email, string otp)
        {
            email = email.ToLowerInvariant();

            if (!_otps.TryGetValue(email, out var entry))
                return false;

            if (DateTime.UtcNow > entry.ExpiresAt)
            {
                _otps.TryRemove(email, out _);
                return false;
            }

            if (entry.Otp != otp)
                return false;

            _otps.TryRemove(email, out _);
            return true;
        }

        private class OtpEntry
        {
            public string Otp { get; set; } = string.Empty;
            public DateTime ExpiresAt { get; set; }
        }
    }
}
