for (const panel of document.querySelectorAll('[data-storage-network]')) {
    const form = panel.closest('form');
    const control = key => form.elements.namedItem('Input.Account.' + key);
    const search = panel.querySelector('[data-subnet-filter]');
    const subscription = panel.querySelector('[data-network-subscription]');
    function filterNetworks() {
        const term = search.value.trim().toLowerCase();
        for (const box of panel.querySelectorAll('input[name="Input.AddSubnets"]')) {
            const row = box.closest('label');
            row.hidden = (subscription.value && row.dataset.subscription !== subscription.value) ||
                !row.textContent.toLowerCase().includes(term);
        }
    }
    const region = form.elements.namedItem('Input.Location');
    if (region && form.id === 'account-create') {
        const updateCompatibility = () => {
            for (const label of panel.querySelectorAll('[data-compatibility]')) {
                label.textContent = label.closest('label').dataset[region.value] || 'Select a region';
            }
        };
        region.addEventListener('change', updateCompatibility);
        updateCompatibility();
    }
    subscription.addEventListener('change', filterNetworks);
    search.addEventListener('input', filterNetworks);
    const access = control('PublicAccess');
    const scope = control('Firewall.DefaultAction');
    const routing = control('Routing');

    function refreshNetwork() {
        const enabled = access.value === 'Enabled';
        panel.querySelector('[data-scope]').hidden = !enabled;
        panel.querySelector('[data-rules]').hidden = !enabled || scope.value !== 'Deny';
        const existing = form.querySelector('[data-existing-rules]');
        if (existing) existing.hidden = panel.querySelector('[data-rules]').hidden;
        panel.querySelector('[data-inactive]').hidden = enabled && scope.value === 'Deny';
        const standard = control('Performance').value === 'Standard';
        routing.querySelector('[value="Internet"]').disabled = !standard;
        panel.querySelector('[data-publication]').hidden = !standard;
        if (!standard) {
            routing.value = 'Microsoft';
            for (const box of panel.querySelectorAll('[data-publication] input[type=checkbox]'))
                box.checked = false;
        }
    }

    form.addEventListener('change', refreshNetwork);
    refreshNetwork();
}
