// 10. gün: asistan sohbet sayfası.
// Kullanıcının mesajını /Asistan/Mesaj adresine JSON olarak gönderir, gelen cevabı ekrana ekler.
(function () {
    var mesajlar = document.getElementById("mesajlar");
    var form = document.getElementById("sohbetFormu");
    var kutu = document.getElementById("mesajKutusu");
    var buton = document.getElementById("gonderButonu");
    // Gizli alandaki CSRF anahtarı (@Html.AntiForgeryToken() üretti)
    var csrf = form.querySelector("input[name=__RequestVerificationToken]").value;

    // Konuşma geçmişi: asistan önceki mesajları hatırlasın diye her istekte gönderilir.
    // Sunucu bunu saklamaz; sayfa yenilenince sohbet sıfırlanır.
    var gecmis = [];

    // Mesaj balonu ekler. textContent kullanıyoruz (innerHTML değil): metindeki HTML çalıştırılmaz (XSS koruması).
    function balonEkle(sinif, metin, araclar) {
        var balon = document.createElement("div");
        balon.className = "mesaj " + sinif;
        balon.textContent = metin;
        if (araclar && araclar.length) {
            var alt = document.createElement("div");
            alt.className = "araclar";
            araclar.forEach(function (ad) {
                var rozet = document.createElement("span");
                rozet.className = "badge text-bg-light border me-1";
                rozet.textContent = "🔧 " + ad;
                alt.appendChild(rozet);
            });
            balon.appendChild(alt);
        }
        mesajlar.appendChild(balon);
        mesajlar.scrollTop = mesajlar.scrollHeight; // en alta kaydır
        return balon;
    }

    async function gonder(metin) {
        metin = metin.trim();
        if (!metin) return; // istemci tarafı doğrulama: boş mesaj gönderilmez

        balonEkle("kullanici", metin);
        kutu.value = "";
        buton.disabled = true;
        var bekleme = balonEkle("asistan bekliyor", "Düşünüyor…");

        try {
            var cevap = await fetch("/Asistan/Mesaj", {
                method: "POST",
                headers: { "Content-Type": "application/json", "RequestVerificationToken": csrf },
                body: JSON.stringify({ mesaj: metin, gecmis: gecmis })
            });
            bekleme.remove();

            if (cevap.status === 401 || cevap.redirected) {
                balonEkle("asistan hata", "Oturumunuz kapanmış. Lütfen tekrar giriş yapın.");
                return;
            }

            var veri = await cevap.json();
            balonEkle(cevap.ok ? "asistan" : "asistan hata", veri.metin, veri.kullanilanAraclar);

            if (cevap.ok) {
                gecmis.push({ rol: "user", metin: metin });
                // Araç sonuçları (id'ler) ekranda gösterilmez ama geçmişe eklenir: asistan sonraki soruda hatırlasın
                gecmis.push({ rol: "model", metin: veri.metin + (veri.aracOzeti ? "\n\n" + veri.aracOzeti : "") });
                gecmis = gecmis.slice(-20); // son 20 mesaj yeter
            }
        } catch (e) {
            bekleme.remove();
            balonEkle("asistan hata", "Sunucuya ulaşılamadı.");
        } finally {
            buton.disabled = false;
            kutu.focus();
        }
    }

    form.addEventListener("submit", function (olay) {
        olay.preventDefault(); // sayfa yenilenmesin
        gonder(kutu.value);
    });

    document.querySelectorAll(".ornek-soru").forEach(function (b) {
        b.addEventListener("click", function () { gonder(b.textContent); });
    });
})();
