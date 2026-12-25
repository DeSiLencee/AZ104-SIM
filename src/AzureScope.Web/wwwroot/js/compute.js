const field = name => document.querySelector('[name="Input.'+name+'"]');
function show(row, active) {
    if (!row) return;
    row.hidden = !active;
    for (const element of row.querySelectorAll('select,input')) element.disabled = !active;
}
function updateCompute() {
    for (const row of document.querySelectorAll('[data-when]'))
        show(row, row.dataset.is.split(' ').includes(field(row.dataset.when)?.value));
    if (field('CreateVnet')) {
        show(document.getElementById('new-vnet'),field('CreateVnet').checked);
        show(document.getElementById('existing-vnet'),!field('CreateVnet').checked);
    }
    const region = field('Location');
    if (region && field('Zone')) {
        const count = Number(region.selectedOptions[0]?.dataset.zones);
        for (const option of field('Zone').options)
            option.disabled = Number(option.value) > count;
        if (Number(field('Zone').value) > count) field('Zone').value = '0';
        if (field('Availability')) {
            const availability = field('Availability');
            availability.querySelector('[value=Zone]').disabled = count === 0;
            if (!count && availability.value === 'Zone') availability.value = 'None';
            for (const option of field('Set').querySelectorAll('[data-region]')) {
                option.disabled = option.dataset.region !== region.value ||
                    option.dataset.subscription !== field('Subscription').value;
                if (option.disabled && option.selected) field('Set').value = '';
            }
        }
    }
    if (field('Availability')) {
        const selected = document.querySelector('[name=Inbound]:checked')?.value === 'Selected';
        show(document.getElementById('selected-inbound'), selected);
        if (selected && !field('Port').value) field('Port').selectedIndex = 0;
        show(document.querySelector('[data-zone]'), field('Availability').value === 'Zone');
        const linux = field('Image').selectedOptions[0]?.dataset.os === 'Linux';
        document.getElementById('licensing').hidden = linux;
        field('Authentication').options[1].disabled = !linux;
        if (!linux) field('Authentication').value = 'Password';
        show(document.querySelector('[data-existing-nsg]'),field('Security').value==='Advanced');
    }
    if(field('NewPublic'))show(document.getElementById('existing-ip'),!field('NewPublic').checked);
}
document.querySelector('[name=Inbound][value=Selected]')?.addEventListener('change', () => {
    field('Security').value = 'Basic';
});
field('Port')?.addEventListener('change', () => { field('Security').value = 'Basic'; });
document.addEventListener('change',updateCompute);
updateCompute();
document.getElementById('size-search')?.addEventListener('input',event=>{
    for(const row of document.querySelectorAll('[data-size]'))
        row.hidden=!row.dataset.size.toLowerCase().includes(event.target.value.toLowerCase());
});
document.addEventListener('submit',event=>{
    const button=event.submitter;
    if(button?.dataset.confirm && !confirm(button.dataset.confirm)){
        event.preventDefault();
        return;
    }
    if(button?.dataset.target){
        const hidden=document.createElement('input');
        hidden.type='hidden';
        hidden.name='Input.Target';
        hidden.value=button.dataset.target;
        event.target.prepend(hidden);
    }
});
