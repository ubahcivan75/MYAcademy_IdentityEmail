namespace MYAcademy_IdentityEmail.Models
{
    /// <summary>Gelen kutusu / gönderilenler listesindeki tek bir satır.</summary>
    public class MessageListItemViewModel
    {
        public int MessageId { get; set; }

        // Karşı taraf: Inbox'ta gönderen, Sendbox'ta alıcı
        public string ContactEmail { get; set; } = string.Empty;
        public string? ContactName { get; set; }
        public string? ContactSurname { get; set; }
        public string? ContactImageUrl { get; set; }

        public string Subject { get; set; } = string.Empty;
        public string Preview { get; set; } = string.Empty;
        public DateTime SendDate { get; set; }
        public bool IsRead { get; set; }
        public string? CategoryName { get; set; }

        // CASE 09
        public bool IsStarred { get; set; }

        /// <summary>Yıldızlılar gibi karışık listelerde: bu mesaj kullanıcıya mı geldi (true) yoksa o mu gönderdi (false)?</summary>
        public bool IsIncoming { get; set; } = true;

        // CASE 10 — Çöp kutusuna taşınma zamanı (sadece çöp kutusu listesinde dolu)
        public DateTime? DeletedAt { get; set; }

        /// <summary>Ad soyad varsa onu, yoksa e-postayı gösterir.</summary>
        public string ContactFullName =>
            string.IsNullOrWhiteSpace(ContactName) ? ContactEmail : $"{ContactName} {ContactSurname}".Trim();
    }
}
