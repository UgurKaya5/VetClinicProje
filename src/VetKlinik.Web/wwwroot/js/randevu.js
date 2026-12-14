(function ($) {
    "use strict";

    $(function () {
        var $form = $("#pcRandevuForm");
        if ($form.length === 0) {
            return;
        }

        var $hayvan = $("#EvcilHayvanId");
        var $hizmet = $("#HizmetId");
        var $tarih = $("#Tarih");
        var $vetInput = $("#VeterinerId");
        var $saatInput = $("#Saat");
        var $slotAlani = $("#pcSlotAlani");
        var $slotUyari = $("#pcSlotUyari");
        var $gonderBtn = $("#pcRandevuGonder");

        var $ozetHayvan = $("#pcOzetHayvan");
        var $ozetHizmet = $("#pcOzetHizmet");
        var $ozetSure = $("#pcOzetSure");
        var $ozetUcret = $("#pcOzetUcret");
        var $ozetHekim = $("#pcOzetHekim");
        var $ozetTarihSaat = $("#pcOzetTarihSaat");

        var seciliHekimAdi = "";
        var aktifIstek = null;
        var baslangicVetId = parseInt($slotAlani.data("secili-vet"), 10) || 0;
        var baslangicSaat = ($slotAlani.data("secili-saat") || "").toString();

        function tarihiBicimle(isoTarih) {
            if (!isoTarih || isoTarih.indexOf("-") === -1) {
                return isoTarih || "";
            }
            var parcalar = isoTarih.split("-");
            if (parcalar.length !== 3) {
                return isoTarih;
            }
            return parcalar[2] + "." + parcalar[1] + "." + parcalar[0];
        }

        function ozetiGuncelle(apiVeri) {
            var $seciliHayvan = $hayvan.find("option:selected");
            $ozetHayvan.text($seciliHayvan.val() ? ($seciliHayvan.data("ad") || $seciliHayvan.text()) : "Seçilmedi");

            var $seciliHizmet = $hizmet.find("option:selected");
            if (apiVeri && apiVeri.hizmetAd) {
                $ozetHizmet.text(apiVeri.hizmetAd);
                $ozetSure.text(apiVeri.sureDakika + " dk");
                $ozetUcret.text(Number(apiVeri.ucret).toLocaleString("tr-TR", { maximumFractionDigits: 0 }) + " ₺");
            } else if ($seciliHizmet.val()) {
                $ozetHizmet.text($seciliHizmet.data("ad") || $seciliHizmet.text());
                $ozetSure.text($seciliHizmet.data("sure") ? ($seciliHizmet.data("sure") + " dk") : "—");
                $ozetUcret.text($seciliHizmet.data("ucret") ? ($seciliHizmet.data("ucret") + " ₺") : "—");
            } else {
                $ozetHizmet.text("Seçilmedi");
                $ozetSure.text("—");
                $ozetUcret.text("—");
            }

            var vetId = parseInt($vetInput.val(), 10) || 0;
            var saat = ($saatInput.val() || "").trim();
            var tarih = ($tarih.val() || "").trim();

            if (vetId > 0 && saat) {
                $ozetHekim.text(seciliHekimAdi || "Seçildi");
                $ozetTarihSaat.text(tarihiBicimle(tarih) + " • " + saat);
            } else {
                $ozetHekim.text("Seçilmedi");
                $ozetTarihSaat.text("Seçilmedi");
            }

            var hazir = Boolean($hayvan.val() && $hizmet.val() && tarih && vetId > 0 && saat);
            $gonderBtn.prop("disabled", !hazir);
        }

        function slotSeciminiTemizle() {
            $vetInput.val("");
            $saatInput.val("");
            seciliHekimAdi = "";
            $slotAlani.find(".pc-slot-btn").removeClass("active").attr("aria-pressed", "false");
            ozetiGuncelle();
        }

        function uyariGoster(mesaj) {
            if (!mesaj) {
                $slotUyari.addClass("d-none").text("");
            } else {
                $slotUyari.removeClass("d-none").text(mesaj);
            }
        }

        function musaitlikYukle(korunacakVetId, korunacakSaat) {
            var hizmetId = $hizmet.val();
            var tarih = $tarih.val();

            uyariGoster("");

            if (!hizmetId || !tarih) {
                slotSeciminiTemizle();
                $slotAlani.html(
                    '<div class="pc-slot-placeholder">Uygun hekim ve saatleri görmek için önce bir <strong>hizmet</strong> ve <strong>tarih</strong> seçin.</div>'
                );
                ozetiGuncelle();
                return;
            }

            if (aktifIstek && aktifIstek.readyState !== 4) {
                aktifIstek.abort();
            }

            slotSeciminiTemizle();
            $slotAlani.html(
                '<div class="pc-slot-placeholder"><span class="spinner-border spinner-border-sm me-2" role="status" aria-hidden="true"></span>Uygun saatler hesaplanıyor...</div>'
            );

            aktifIstek = $.getJSON("/api/musaitlik", { hizmetId: hizmetId, tarih: tarih })
                .done(function (veri) {
                    ozetiGuncelle(veri);

                    if (veri.klinikKapaliMi) {
                        $slotAlani.html(
                            '<div class="pc-slot-placeholder"><strong>Klinik seçilen tarihte kapalıdır.</strong><br/><span class="small">Lütfen Pazartesi–Cumartesi arasında başka bir gün seçin.</span></div>'
                        );
                        return;
                    }

                    if (!veri.hekimler || veri.hekimler.length === 0) {
                        $slotAlani.html(
                            '<div class="pc-slot-placeholder"><strong>Bu hizmet ve tarih için uygun saat bulunamadı.</strong><br/><span class="small">Farklı bir tarih veya hizmet seçerek yeniden deneyebilirsiniz.</span></div>'
                        );
                        return;
                    }

                    var $liste = $('<div class="d-grid gap-3"></div>');
                    var $eslesenButon = null;

                    $.each(veri.hekimler, function (_, hekim) {
                        var $kart = $('<div class="pc-slot-vet-card"></div>');
                        var $baslik = $('<div class="d-flex justify-content-between align-items-baseline flex-wrap gap-2 mb-3"></div>');
                        $baslik.append($('<div class="fw-semibold text-dark"></div>').text(hekim.veterinerAdSoyad));
                        $baslik.append($('<span class="small text-secondary"></span>').text(hekim.veterinerUnvan + " • " + hekim.saatler.length + " uygun saat"));
                        $kart.append($baslik);

                        var $grid = $('<div class="pc-slot-grid"></div>');
                        $.each(hekim.saatler, function (_, saat) {
                            var $btn = $('<button type="button" class="pc-slot-btn" aria-pressed="false"></button>')
                                .text(saat)
                                .attr("data-vet-id", hekim.veterinerId)
                                .attr("data-vet-ad", hekim.veterinerAdSoyad)
                                .attr("data-saat", saat);

                            if (korunacakVetId && korunacakSaat && hekim.veterinerId === korunacakVetId && saat === korunacakSaat) {
                                $eslesenButon = $btn;
                            }

                            $grid.append($btn);
                        });

                        $kart.append($grid);
                        $liste.append($kart);
                    });

                    $slotAlani.empty().append($liste);

                    if ($eslesenButon) {
                        $eslesenButon.trigger("click");
                    }
                })
                .fail(function (xhr, status) {
                    if (status === "abort") {
                        return;
                    }
                    var detay = (xhr.responseJSON && (xhr.responseJSON.detail || xhr.responseJSON.title))
                        || "Uygun saatler yüklenirken bir hata oluştu. Lütfen tekrar deneyin.";
                    $slotAlani.html($('<div class="pc-slot-placeholder text-danger"></div>').text(detay));
                });
        }

        $slotAlani.on("click", ".pc-slot-btn", function () {
            var $btn = $(this);
            $slotAlani.find(".pc-slot-btn").removeClass("active").attr("aria-pressed", "false");
            $btn.addClass("active").attr("aria-pressed", "true");

            $vetInput.val($btn.attr("data-vet-id"));
            $saatInput.val($btn.attr("data-saat"));
            seciliHekimAdi = $btn.attr("data-vet-ad") || "";

            uyariGoster("");
            ozetiGuncelle();
        });

        $hayvan.on("change", function () {
            ozetiGuncelle();
        });

        $hizmet.on("change", function () {
            musaitlikYukle(0, "");
        });

        $tarih.on("change", function () {
            musaitlikYukle(0, "");
        });

        $form.on("submit", function (e) {
            if (!($vetInput.val() && $saatInput.val())) {
                e.preventDefault();
                uyariGoster("Lütfen yukarıdaki listeden uygun bir hekim ve randevu saati seçiniz.");
                return false;
            }
            return true;
        });

        ozetiGuncelle();
        if ($hizmet.val() && $tarih.val()) {
            musaitlikYukle(baslangicVetId, baslangicSaat);
        }
    });
})(jQuery);
