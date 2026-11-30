using System;
using System.Net.Http;
using MySqlConnector;

namespace ShotPost.Services;

/// <summary>
/// Translates common technical errors (MySQL, network) into understandable messages with
/// instructions on what to do. The original message is kept briefly after it as a detail.
/// </summary>
public static class FehlerText
{
    public static string Describe(Exception ex)
    {
        var text = ex switch
        {
            MySqlException { ErrorCode: MySqlErrorCode.AccessDenied } =>
                "Benutzername oder Passwort für die Meyton-Datenbank ist falsch. Prüfe die Angaben unter Einstellungen › Datenbank.",
            MySqlException { ErrorCode: MySqlErrorCode.UnknownDatabase } =>
                "Die angegebene Datenbank gibt es nicht (meist heißt sie SSMDB2). Prüfe den Datenbanknamen unter Einstellungen › Datenbank.",
            MySqlException { ErrorCode: MySqlErrorCode.UnableToConnectToHost } =>
                "Die Meyton-Datenbank ist nicht erreichbar. Prüfe Adresse und Port unter Einstellungen › Datenbank und ob der Meyton-Rechner eingeschaltet ist.",
            HttpRequestException =>
                "Der Server ist nicht erreichbar. Prüfe die Netzwerkverbindung und die Server-Adresse unter Einstellungen › Server.",
            _ => null,
        };

        return text is null ? ex.Message : $"{text} (Details: {ex.Message})";
    }
}
