(() => {
    'use strict';
    const box = document.getElementById('appointment-availability');
    if (!box) return;
    const pet = document.getElementById('PetId'), service = document.getElementById('ServiceId'),
        vet = document.getElementById('VeterinarianId'), date = document.getElementById('Date'),
        time = document.getElementById('StartTime'), message = document.getElementById('slot-message'),
        buttons = document.getElementById('slot-buttons');
    const form = box.closest('form');
    const placeholder = vet.options[0];
    const allVeterinarians = Array.from(vet.options).filter(option => option.value);
    let assignments;
    try { assignments = JSON.parse(box.dataset.veterinarianServices); }
    catch { assignments = null; }
    function filterVeterinarians() {
        const previous = vet.value;
        const eligible = assignments && service.value
            ? allVeterinarians.filter(option => (assignments[option.value] || []).includes(Number(service.value)))
            : [];
        placeholder.textContent = !service.value ? 'Önce hizmet seçiniz'
            : eligible.length ? 'Veteriner seçiniz' : 'Bu hizmeti veren veteriner yok';
        vet.replaceChildren(placeholder, ...eligible);
        vet.value = eligible.some(option => option.value === previous) ? previous : '';
        vet.disabled = !service.value || eligible.length === 0;
        if (!vet.value) time.value = '';
    }
    let request = 0;
    async function refresh() {
        const version = ++request;
        const previousTime = time.value;
        time.value = '';
        buttons.replaceChildren();
        if (!assignments) {
            message.textContent = 'Veteriner seçenekleri yüklenemedi. Sayfayı yenileyiniz.';
            return;
        }
        if (service.value && vet.disabled) {
            message.textContent = 'Seçilen hizmeti veren aktif veteriner bulunamadı.';
            return;
        }
        if (!pet.value || !service.value || !vet.value || !date.value) {
            message.textContent = 'Hayvan, hizmet, veteriner ve tarih seçiniz.';
            return;
        }
        const query = new URLSearchParams({petId: pet.value, serviceId: service.value, veterinarianId: vet.value, date: date.value});
        if (box.dataset.editId) query.set('appointmentId', box.dataset.editId);
        message.textContent = 'Uygun saatler sorgulanıyor…';
        try {
            const response = await fetch(`${box.dataset.url}?${query}`, {credentials: 'same-origin', cache: 'no-store'});
            if (version !== request) return;
            if (!response.ok || !response.headers.get('content-type')?.includes('application/json')) {
                message.textContent = 'Uygun saatler alınamadı. Seçimlerinizi ve oturumunuzu kontrol ediniz.';
                return;
            }
            const data = await response.json();
            if (version !== request) return;
            message.textContent = `${data.durationMinutes} dk · ${Number(data.price).toLocaleString('tr-TR', {minimumFractionDigits: 2})} TL · ${data.slots.length ? 'Uygun bir saat seçiniz.' : 'Uygun saat bulunamadı.'}`;
            function selectSlot(selectedButton, slot) {
                time.value = slot.startTime;
                for (const button of buttons.children) {
                    const selected = button === selectedButton;
                    button.classList.toggle('btn-primary', selected);
                    button.classList.toggle('btn-outline-primary', !selected);
                    button.setAttribute('aria-pressed', String(selected));
                }
            }
            for (const slot of data.slots) {
                const button = document.createElement('button');
                button.type = 'button'; button.className = 'btn btn-sm btn-outline-primary';
                button.textContent = `${slot.startTime}–${slot.endTime}`;
                button.setAttribute('aria-pressed', 'false');
                button.addEventListener('click', () => selectSlot(button, slot));
                buttons.append(button);
                if (slot.startTime === previousTime) selectSlot(button, slot);
            }
        } catch {
            if (version === request) {
                time.value = '';
                buttons.replaceChildren();
                message.textContent = 'Uygun saatler alınamadı. Seçimlerinizi kontrol edip tekrar deneyiniz.';
            }
        }
    }
    for (const field of [pet, service, vet, date]) field.addEventListener('change', () => {
        time.value = '';
        if (field === service) filterVeterinarians();
        refresh();
    });
    form.addEventListener('submit', event => {
        if (!time.value) {
            event.preventDefault();
            message.textContent = 'Kaydetmeden önce uygun bir başlangıç saati seçiniz.';
        }
    });
    filterVeterinarians();
    refresh();
})();
