// 10. gün: arayüz yardımcıları. Doğrulama ayarları wwwroot/js/dogrulama.js dosyasında.

// Sunucudan hatayla dönen sayfada (ModelState hatalı) alanlar da kırmızı çerçeveli görünsün
document.querySelectorAll(".input-validation-error").forEach(function (alan) {
    alan.classList.add("is-invalid");
});

// Çift tıklama koruması: form gönderilirken buton pasif olur, aynı kayıt iki kez oluşmaz.
// Form geçersizse istemci doğrulaması gönderimi durdurur (olay buraya ulaşmaz ya da iptal edilmiş gelir), buton açık kalır.
document.addEventListener("submit", function (olay) {
    var form = olay.target;
    if (olay.defaultPrevented) return;
    // GET formları (randevu sayfasındaki seçimler gibi) tekrar tekrar gönderilebilmeli
    if ((form.method || "get").toLowerCase() !== "post") return;
    form.querySelectorAll("button[type=submit]").forEach(function (buton) {
        // Gönderimin kendisi bittikten sonra pasifleştir, yoksa tarayıcı buton değerini göndermez
        setTimeout(function () { buton.disabled = true; }, 0);
    });
});

// Tarayıcının "Geri" düğmesiyle sayfa önbellekten dönerse butonlar yeniden açılsın
window.addEventListener("pageshow", function () {
    document.querySelectorAll("button[type=submit]:disabled").forEach(function (buton) {
        buton.disabled = false;
    });
});