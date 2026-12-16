// Shared presentation enhancements; all authorization and writes remain server-side.
(function () {
    "use strict";
    function setupPetForm() {
        const policy = document.getElementById("pet-input-policy");
        if (!policy) return;
        const form = policy.closest("form");
        const species = form.elements.namedItem("Species");
        const birth = form.elements.namedItem("BirthDate");
        const weight = form.elements.namedItem("Weight");
        const hint = document.getElementById("pet-weight-hint");
        if (!species || !birth || !weight) return;
        function limits() {
            const value = species.value.trim().toLocaleLowerCase("tr-TR");
            if (value === "kedi" || value === "cat") return { min: policy.dataset.catMin, kg: Number(policy.dataset.catKg) };
            if (["köpek", "kopek", "dog"].includes(value)) return { min: policy.dataset.dogMin, kg: Number(policy.dataset.dogKg) };
            return { min: policy.dataset.generalMin, kg: Number(policy.dataset.generalKg) };
        }
        function update() {
            const limit = limits();
            birth.min = limit.min;
            if (hint) hint.textContent = `Örnek: 4,25 kg veya 0,066 kg (66 g). Bu tür için giriş sınırı: 0,001–${limit.kg} kg.`;
        }
        update();
        species.addEventListener("input", update);
        const $ = window.jQuery;
        if ($ && $.validator && $.validator.unobtrusive) {
            $.validator.unobtrusive.parse(form);
            $.validator.addMethod("patiBirth", function (value, element) {
                return this.optional(element) || (value >= limits().min && value <= policy.dataset.today);
            }, "Tür için geçerli bir doğum tarihi giriniz.");
            $.validator.addMethod("patiWeight", function (value, element) {
                if (this.optional(element)) return true;
                if (!/^[0-9]{1,4}([.,][0-9]{1,3})?$/.test(value)) return false;
                const number = Number(value.replace(",", "."));
                return number >= 0.001 && number <= limits().kg;
            }, "Tür için geçerli bir kilo giriniz.");
            $(birth).rules("add", {
                patiBirth: true,
                messages: {
                    min: "Doğum tarihi bu tür için izin verilen yaş sınırını aşamaz.",
                    max: "Doğum tarihi gelecekte olamaz.",
                    patiBirth: "Tür için geçerli bir doğum tarihi giriniz."
                }
            });
            $(weight).rules("add", { patiWeight: true });
            species.addEventListener("change", function () { if (birth.value) $(birth).valid(); if (weight.value) $(weight).valid(); });
        } else {
            // Native fallback if optional JS validation libraries are unavailable.
            const validate = function () {
                const number = Number(weight.value.replace(",", "."));
                birth.setCustomValidity(birth.value && (birth.value < limits().min || birth.value > policy.dataset.today) ? "Tür için geçerli bir doğum tarihi giriniz." : "");
                weight.setCustomValidity(weight.value && (!/^[0-9]{1,4}([.,][0-9]{1,3})?$/.test(weight.value) || number < 0.001 || number > limits().kg) ? "Tür için geçerli bir kilo giriniz." : "");
            };
            birth.addEventListener("input", validate); weight.addEventListener("input", validate); species.addEventListener("input", validate); validate();
        }
    }
    function ready() { setupPetForm(); }
    if (document.readyState === "loading") document.addEventListener("DOMContentLoaded", ready); else ready();
})();
