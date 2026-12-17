// 10. gün: istemci tarafı doğrulamanın (jQuery Validate) Bootstrap ile uyumlu görünmesi.
// jQuery Validate hatalı alana "input-validation-error" sınıfı ekler; Bootstrap kırmızı çerçeve için
// "is-invalid" sınıfını bekler. Bu ayar ikisini birden ekler/kaldırır.
// _ValidationScriptsPartial içinde, kütüphanelerden hemen sonra yüklenir (sayfa hazır olmadan önce).
jQuery.validator.setDefaults({
    highlight: function (eleman, hataSinifi) {
        jQuery(eleman).addClass(hataSinifi).addClass("is-invalid");
    },
    unhighlight: function (eleman, hataSinifi) {
        jQuery(eleman).removeClass(hataSinifi).removeClass("is-invalid");
    }
});

// jQuery Validate'in kendi (İngilizce) mesajları Türkçeleştirilir.
// Modeldeki [Required], [Range] vb. etiketlerin mesajları zaten Türkçe (data-val-* özniteliklerinden gelir);
// bunlar ise input'taki min="5", max="480", step="5" gibi HTML özniteliklerinden doğan kurallar için.
// {0}: kuraldaki değer (ör. min="5" ise 5)
jQuery.extend(jQuery.validator.messages, {
    required: "Bu alan zorunludur.",
    email: "Geçerli bir e-posta adresi girin.",
    url: "Geçerli bir adres (URL) girin.",
    date: "Geçerli bir tarih girin.",
    number: "Geçerli bir sayı girin.",
    digits: "Yalnızca rakam girin.",
    equalTo: "Değerler eşleşmiyor.",
    maxlength: jQuery.validator.format("En fazla {0} karakter girin."),
    minlength: jQuery.validator.format("En az {0} karakter girin."),
    rangelength: jQuery.validator.format("{0} ile {1} karakter arasında girin."),
    range: jQuery.validator.format("{0} ile {1} arasında bir değer girin."),
    max: jQuery.validator.format("{0} veya daha küçük bir değer girin."),
    min: jQuery.validator.format("{0} veya daha büyük bir değer girin."),
    step: jQuery.validator.format("{0} sayısının katı olan bir değer girin.")
});