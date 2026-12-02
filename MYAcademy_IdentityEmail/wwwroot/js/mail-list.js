/* =========================================================
   Postane — Mesaj listesi etkileşimleri (Inbox / Sendbox)
   Veri SUNUCUDAN gelir; bu dosya yalnızca anlık filtreleme,
   seçim ve toplu işlem butonlarının görünümünü yönetir.
   ========================================================= */
(function () {
    const mailList = document.getElementById('mailList');
    if (!mailList) return;

    const selectAll = document.getElementById('selectAll');
    const searchInput = document.getElementById('inboxSearch');
    const toolbar = document.getElementById('inboxToolbar');
    const selectionInfo = document.getElementById('selectionInfo');
    const mailEmpty = document.getElementById('mailEmpty');
    let activeFilter = 'all';

    const allMails = () => [...mailList.querySelectorAll('.mail-item')];
    const visibleMails = () => allMails().filter(m => !m.hidden);
    const checkOf = m => m.querySelector('.mail-check');
    const selectedMails = () => allMails().filter(m => checkOf(m)?.checked);

    // ---- Anlık filtreleme (sekme + arama kutusu) ----
    function applyFilters() {
        const term = (searchInput?.value || '').trim().toLocaleLowerCase('tr');
        // Sunucuda arama yapıldıysa liste zaten filtreli gelir; aynı kelimeyle tekrar süzmeye gerek yok
        const serverTerm = (searchInput?.defaultValue || '').trim().toLocaleLowerCase('tr');
        const localTerm = term === serverTerm ? '' : term;
        let visible = 0;

        allMails().forEach(mail => {
            const matchesTab =
                activeFilter === 'unread' ? mail.dataset.read === 'false' :
                activeFilter === 'starred' ? mail.dataset.starred === 'true' : true;
            const text = mail.textContent.toLocaleLowerCase('tr');
            mail.hidden = !(matchesTab && text.includes(localTerm));
            if (!mail.hidden) visible++;
        });

        if (mailEmpty) mailEmpty.hidden = visible > 0;
        updateSelection();
    }

    document.querySelectorAll('.inbox-filter').forEach(btn => {
        btn.addEventListener('click', () => {
            document.querySelectorAll('.inbox-filter').forEach(b => b.classList.remove('active'));
            btn.classList.add('active');
            activeFilter = btn.dataset.filter;
            applyFilters();
        });
    });
    searchInput?.addEventListener('input', applyFilters);

    // ---- Seçim ----
    function updateSelection() {
        const visible = visibleMails();
        const selected = selectedMails();
        allMails().forEach(m => m.classList.toggle('is-selected', !!checkOf(m)?.checked));

        if (selectAll) {
            const allSelected = visible.length > 0 && visible.every(m => checkOf(m)?.checked);
            selectAll.checked = allSelected;
            selectAll.indeterminate = selected.length > 0 && !allSelected;
        }
        toolbar?.classList.toggle('has-selection', selected.length > 0);
        if (selectionInfo) selectionInfo.textContent = selected.length ? `${selected.length} mesaj seçildi` : '';
    }

    selectAll?.addEventListener('change', () => {
        // Gizlenmiş (filtre dışı) mesajlar seçilmez
        allMails().forEach(m => { const c = checkOf(m); if (c) c.checked = !m.hidden && selectAll.checked; });
        updateSelection();
    });
    mailList.addEventListener('change', e => { if (e.target.classList.contains('mail-check')) updateSelection(); });

    // Satırın boş bir yerine tıklayınca mesajı aç
    mailList.addEventListener('click', e => {
        if (e.target.closest('a, input, label, button')) return;
        const link = e.target.closest('.mail-item')?.querySelector('.mail-body');
        if (link) window.location = link.href;
    });

    // Toplu işlem formu: seçim yoksa gönderme
    document.getElementById('bulkForm')?.addEventListener('submit', e => {
        if (selectedMails().length === 0) e.preventDefault();
    });

    // Bildirim (toast) birkaç saniye sonra kaybolsun
    const toast = document.getElementById('mailToast');
    if (toast) setTimeout(() => toast.classList.add('is-hiding'), 3000);

    // star.js yıldız değiştirince sekme filtresi ve sayaç güncellensin
    document.addEventListener('mail:starchanged', () => {
        const c = document.querySelector('[data-count="starred"]');
        if (c) c.textContent = allMails().filter(m => m.dataset.starred === 'true').length;
        applyFilters();
    });
    window.applyMailFilters = applyFilters;

    applyFilters();
})();
