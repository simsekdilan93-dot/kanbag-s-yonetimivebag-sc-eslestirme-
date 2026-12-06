// Kan Bağışı — ortak arayüz davranışları (Hafta 14: kullanılabilirlik).
// Sayfa JavaScript olmadan da çalışır; bunlar yalnızca kolaylıktır, asıl kurallar sunucudadır.

// 1) Geri alınamayan işlemlerde onay: <form data-onay="Emin misiniz?">
//    Yakalama aşamasında çalışır: onay, aşağıdaki "tek gönderim" kilidinden önce sorulur.
document.addEventListener("submit", (e) => {
  const mesaj = e.target.dataset?.onay;
  if (mesaj && !window.confirm(mesaj)) e.preventDefault();
}, true);

// 2) Çift gönderimi önleme: gönderilen formun düğmesi kilitlenir ve "İşleniyor…" yazar.
//    Yavaş işlemlerde (yapay zekâ tahmini, harici servisler) iki kez tıklanınca aynı kaydın iki kez
//    oluşması engellenir (sunucu tarafındaki asıl koruma: Hata H13-04). Doğrulama hatası varsa
//    (jQuery doğrulaması gönderimi iptal eder → defaultPrevented) düğme kilitlenmez.
document.addEventListener("submit", (e) => {
  if (e.defaultPrevented) return;
  const dugme = e.submitter ?? e.target.querySelector("button[type=submit]");
  if (!dugme || dugme.dataset.kilitli) return;
  // Devre dışı düğmenin name/value değeri (ör. yanit=Kabul) gönderilmez; gizli alana kopyalanır.
  if (dugme.name) {
    const gizli = document.createElement("input");
    gizli.type = "hidden";
    gizli.name = dugme.name;
    gizli.value = dugme.value;
    e.target.appendChild(gizli);
  }
  dugme.dataset.kilitli = "1";
  dugme.dataset.eskiMetin = dugme.innerHTML;
  dugme.setAttribute("aria-busy", "true");
  setTimeout(() => { dugme.disabled = true; dugme.textContent = "İşleniyor…"; }, 0);
});

// Tarayıcının "geri" düğmesiyle dönülünce (sayfa önbellekten gelir) kilitli düğmeler yeniden açılır.
window.addEventListener("pageshow", () => {
  document.querySelectorAll("button[data-kilitli]").forEach((d) => {
    d.disabled = false;
    d.innerHTML = d.dataset.eskiMetin;
    delete d.dataset.kilitli;
    d.removeAttribute("aria-busy");
  });
});

// 3) Parolayı göster / gizle (v1.8.0): her parola alanının yanına bir göz düğmesi eklenir. Telefonda yazarken
//    yanlış harf görülebilsin diye. Düğme formun gönder düğmesi değildir (type="button"); durumu ekran okuyucuya
//    aria-pressed ile bildirilir. Form gönderilmeden önce alan yeniden gizlenir (tarayıcı geçmişinde açık kalmasın).
(() => {
  const goz = '<svg width="18" height="18" viewBox="0 0 24 24" aria-hidden="true" focusable="false"><path fill="currentColor" d="M12 5c5 0 9 4.5 10 7-1 2.5-5 7-10 7S3 14.5 2 12c1-2.5 5-7 10-7Zm0 3a4 4 0 1 0 0 8 4 4 0 0 0 0-8Zm0 2a2 2 0 1 1 0 4 2 2 0 0 1 0-4Z"/></svg>';
  const gozKapali = '<svg width="18" height="18" viewBox="0 0 24 24" aria-hidden="true" focusable="false"><path fill="currentColor" d="M3.3 2.3 21.7 20.7l-1.4 1.4-3.4-3.4A11 11 0 0 1 12 19c-5 0-9-4.5-10-7a13 13 0 0 1 4.2-5.4L1.9 3.7l1.4-1.4ZM12 5c5 0 9 4.5 10 7a13 13 0 0 1-2.9 4.1L16 13a4 4 0 0 0-5-5L8.6 5.6A11 11 0 0 1 12 5Zm-3.9 4.5A4 4 0 0 0 14.5 15.9l-1.6-1.6a2 2 0 0 1-2.6-2.6L8.1 9.5Z"/></svg>';

  document.querySelectorAll('input[type="password"]').forEach((alan) => {
    const sarmal = document.createElement("div");
    sarmal.className = "input-group kb-parola";
    alan.parentNode.insertBefore(sarmal, alan);
    sarmal.appendChild(alan);

    const dugme = document.createElement("button");
    dugme.type = "button";
    dugme.className = "btn btn-outline-secondary";
    dugme.setAttribute("aria-pressed", "false");
    dugme.setAttribute("aria-label", "Parolayı göster");
    if (alan.id) dugme.setAttribute("aria-controls", alan.id);
    dugme.innerHTML = goz;
    sarmal.appendChild(dugme);

    const ayarla = (goster) => {
      alan.type = goster ? "text" : "password";
      dugme.setAttribute("aria-pressed", String(goster));
      dugme.setAttribute("aria-label", goster ? "Parolayı gizle" : "Parolayı göster");
      dugme.innerHTML = goster ? gozKapali : goz;
    };
    dugme.addEventListener("click", () => { ayarla(alan.type === "password"); alan.focus(); });
    alan.form?.addEventListener("submit", () => ayarla(false), true);
  });
})();
