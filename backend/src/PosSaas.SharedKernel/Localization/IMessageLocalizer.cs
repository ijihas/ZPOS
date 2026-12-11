// Translates a message code (errors.{lang}.json) into the request's language, for messages inside successful
// responses (e.g. the rows an import skipped). Error responses are translated by the API's problem details.
namespace PosSaas.SharedKernel.Localization;

public interface IMessageLocalizer
{
    /// <summary>The message for the code in the current culture, or the code itself when unknown.</summary>
    string Translate(string code);
}
