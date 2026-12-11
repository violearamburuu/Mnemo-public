using Mnemo.Application.Cards;
using Mnemo.Application.Exams;
using Mnemo.Application.Llm;

namespace Mnemo.Web.Services;

/// <summary>What the student sees when something fails, in Spanish (Uruguay).</summary>
public static class ErrorMessages
{
    public static string For(Exception exception) => exception switch
    {
        LlmException llm => For(llm.Kind),
        NoNotesForExamException => "No hay apuntes en esta materia (o nota) para armar preguntas.",
        CardNotFoundException => "Esa tarjeta ya no existe (puede que se haya borrado al importar). Empezá un repaso nuevo.",
        ArgumentException => "Revisá lo que escribiste: está vacío o es demasiado largo.",
        _ => "Algo salió mal. Probá de nuevo en un rato.",
    };

    public static string For(LlmErrorKind kind) => kind switch
    {
        LlmErrorKind.NotConfigured => "Mnemo todavía no tiene una clave de IA. Cargala en Configuración (⚙ arriba).",
        LlmErrorKind.Misconfigured => "La configuración de este proveedor está incompleta (URL o modelos en appsettings.json).",
        LlmErrorKind.Unauthorized or LlmErrorKind.Forbidden => "La clave de IA no es válida o no tiene permiso para este modelo.",
        LlmErrorKind.RateLimited => "Se alcanzó el límite gratuito de la IA por ahora. Esperá un minuto y probá de nuevo.",
        LlmErrorKind.Unavailable => "El servicio de IA no responde. Probá de nuevo en un rato.",
        LlmErrorKind.Timeout => "La IA tardó demasiado en responder. Probá de nuevo.",
        LlmErrorKind.InvalidResponse => "La IA devolvió una respuesta que no se pudo usar. Probá de nuevo.",
        _ => "Algo salió mal con la IA. Probá de nuevo.",
    };
}
