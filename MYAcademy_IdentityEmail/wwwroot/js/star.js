/* =========================================================
   Postane — Yıldız ekle / kaldır (Case 09)
   [data-star-id] olan her butona tıklanınca sunucuya AJAX
   POST atılır, sonuç gelince ikon ve sayaçlar güncellenir.
   ========================================================= */
(function () {
    const token = document.querySelector('#ajaxTokenForm input[name="__RequestVerificationToken"]')?.value;

    document.addEventListener('click', async e => {
        const btn = e.target.closest('[data-star-id]');
        if (!btn) return;
        e.preventDefault();
        e.stopPropagation();
        if (btn.dataset.busy) return;          // Çift tıklamayı yok say
        btn.dataset.busy = '1';

        const icon = btn.querySelector('i');
        const row = btn.closest('.mail-item');
        const wasStarred = btn.getAttribute('aria-pressed') === 'true';

        // İyimser güncelleme: önce ekranı değiştir, hata olursa geri al
        render(!wasStarred);
        btn.classList.add('star-pop');

        try {
            const res = await fetch(`/Message/ToggleStar/${btn.dataset.starId}`, {
                method: 'POST',
                headers: { 'RequestVerificationToken': token || '', 'X-Requested-With': 'XMLHttpRequest' }
            });
            // Oturum düşmüşse (Case 15: AJAX'ta 401 döner) giriş sayfasına git
            if (res.status === 401) { window.location = '/Login/SignIn?returnUrl=' + encodeURIComponent(location.pathname + location.search); return; }
            if (!res.ok) throw new Error(res.status);
            const data = await res.json();
            render(data.starred);

            // Sidebar sayacı
            const counter = document.getElementById('sidebarStarredCount');
            if (counter) {
                counter.textContent = data.count;
                counter.hidden = data.count === 0;
            }

            // Yıldızlılar sayfasında yıldızı kaldırılan satır listeden çıkar
            if (!data.starred && row && row.closest('[data-remove-on-unstar]')) {
                row.classList.add('is-removing');
                setTimeout(() => { row.remove(); document.dispatchEvent(new Event('mail:starchanged')); updateStarredHeader(); }, 250);
            }
        } catch {
            render(wasStarred);
            alert('Yıldız güncellenemedi, lütfen tekrar dene.');
        } finally {
            delete btn.dataset.busy;
            setTimeout(() => btn.classList.remove('star-pop'), 300);
            document.dispatchEvent(new Event('mail:starchanged'));
        }

        function render(on) {
            btn.setAttribute('aria-pressed', on ? 'true' : 'false');
            if (icon) icon.className = on ? 'bi bi-star-fill' : 'bi bi-star';
            if (row) row.dataset.starred = on ? 'true' : 'false';
        }
    });

    function updateStarredHeader() {
        const total = document.getElementById('starredTotal');
        if (total) total.textContent = document.querySelectorAll('#mailList .mail-item').length;
    }
})();
