namespace MYAcademy_IdentityEmail.Entities
{
    public class Message
    {
        public int MessageId { get; set; }
        public string ReceiverEmail { get; set; }
        public string SenderEmail { get; set; }
        public string Subject { get; set; }
        public DateTime SendDate { get; set; }
        public string MessageDetail { get; set; }
        public bool IsRead { get; set; }

        // CASE 08 — Taslak: true ise mesaj gönderilmemiştir; sadece gönderen görür.
        // Taslakta SendDate "son düzenleme zamanı" olarak kullanılır.
        public bool IsDraft { get; set; }

        // CASE 09 — Yıldız KİŞİYE ÖZEL: aynı mesajı gönderen ve alan birbirinden bağımsız yıldızlar
        public bool IsStarredBySender { get; set; }
        public bool IsStarredByReceiver { get; set; }

        // CASE 10 — Çöp kutusu (Soft Delete), yine KİŞİYE ÖZEL
        // DeletedAt dolu  → o kullanıcının çöp kutusunda (geri yüklenebilir)
        // IsPurgedBy...   → o kullanıcı kalıcı sildi, artık hiç göremez
        // İki taraf da kalıcı silince satır veritabanından gerçekten silinir.
        public DateTime? SenderDeletedAt { get; set; }
        public DateTime? ReceiverDeletedAt { get; set; }
        public bool IsPurgedBySender { get; set; }
        public bool IsPurgedByReceiver { get; set; }

        // CASE 11 — Etiket de KİŞİYE ÖZEL:
        //   CategoryId         → gönderenin etiketi (mesajı yazarken seçtiği)
        //   ReceiverCategoryId → alıcının etiketi (gönderimde gönderenin etiketiyle başlar, alıcı değiştirebilir)
        public int? ReceiverCategoryId { get; set; }
        public Category? ReceiverCategory { get; set; }
        public int CategoryId { get; set; }
        public Category Category { get; set; }
    }
}
