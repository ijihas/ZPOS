// IMessageLocalizer over the API's error catalogue (current UI culture, set from Accept-Language).
using PosSaas.SharedKernel.Localization;

namespace PosSaas.Api.Localization;

public sealed class MessageLocalizer : IMessageLocalizer
{
    public string Translate(string code) => ErrorLocalizer.Translate(code) ?? code;
}
