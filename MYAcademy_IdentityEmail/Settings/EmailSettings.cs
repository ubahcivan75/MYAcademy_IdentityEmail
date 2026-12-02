namespace MYAcademy_IdentityEmail.Settings
{
    /// <summary>
    /// appsettings.json + User Secrets içindeki "EmailSettings" bölümüne bağlanır.
    /// Şifre ASLA kodda veya appsettings.json içinde tutulmaz → User Secrets.
    /// </summary>
    public class EmailSettings
    {
        public string Host { get; set; } = "smtp.gmail.com";
        public int Port { get; set; } = 587;
        public string SenderName { get; set; } = "Postane";
        public string SenderEmail { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
    }
}
