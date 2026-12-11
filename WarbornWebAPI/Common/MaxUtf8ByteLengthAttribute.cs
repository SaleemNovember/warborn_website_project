using System.ComponentModel.DataAnnotations;
using System.Text;

namespace WarbornWebAPI.Common
{
    [AttributeUsage(AttributeTargets.Property | AttributeTargets.Field | AttributeTargets.Parameter)]
    public sealed class MaxUtf8ByteLengthAttribute : ValidationAttribute
    {
        private readonly int _maxBytes;

        public MaxUtf8ByteLengthAttribute(int maxBytes)
        {
            _maxBytes = maxBytes;
        }

        public override bool IsValid(object? value)
        {
            return value is not string text || Encoding.UTF8.GetByteCount(text) <= _maxBytes;
        }
    }
}
