for (const select of document.querySelectorAll('select:has(option[data-owner])')) {
    const parent = document.getElementById(select.dataset.parent ?? 'subscription');
    const filter = () => {
        for (const option of select.querySelectorAll('[data-owner]')) {
            option.hidden = option.dataset.owner !== parent.value;
            if (option.hidden && option.selected) select.value = '';
        }
    };
    parent.addEventListener('change',filter);
    filter();
}
for (const mode of document.querySelectorAll('[data-mode]')) {
    const toggle = () => {
        document.querySelector('[data-ip="'+mode.name+'"]').hidden = mode.value !== 'IP Addresses';
        document.querySelector('[data-tag="'+mode.name+'"]').hidden = mode.value !== 'Service Tag';
    };
    toggle();
    mode.addEventListener('change',toggle);
}
document.getElementById('preset')?.addEventListener('change',event=>{
    if (!event.target.value) return;
    document.querySelector('[name="Input.Rule.DestinationPorts"]').value = event.target.value;
    document.querySelector('[name="Input.Rule.Protocol"][value="TCP"]').checked = true;
});
const defaults = document.getElementById('toggle-default');
if (defaults) {
    const filters = [...document.querySelectorAll('[data-rule-field]')];
    const search = document.getElementById('rule-filter');
    const protocol = document.getElementById('rule-protocol');
    const action = document.getElementById('rule-action');
    let hidden = false;
    function applyRules() {
        for (const row of document.querySelectorAll('[data-rule]')) {
            row.hidden = filters.some(f => f.value !== "All" && row.dataset[f.dataset.ruleField] !== f.value) ||
                hidden && row.dataset.default === 'True' ||
                !row.dataset.rule.toLowerCase().includes(search.value.toLowerCase()) ||
                protocol.value !== 'All' && row.dataset.protocol !== protocol.value ||
                action.value !== 'All' && row.dataset.action !== action.value;
        }
    }
    defaults.addEventListener('click',()=>{
        hidden = !hidden;
        defaults.textContent = hidden ? 'Show default rules' : 'Hide default rules';
        defaults.setAttribute('aria-pressed', String(hidden));
        applyRules();
    });
    for (const control of [search, protocol, action, ...filters]) control.addEventListener('input',applyRules);
}
for(const endpoint of document.querySelectorAll('[data-endpoint]')){
    const fields=document.getElementById(endpoint.dataset.endpoint+'Fields');
    const sync=()=>{
        fields.hidden=Boolean(endpoint.value);
        for(const control of fields.querySelectorAll('input,select'))control.disabled=fields.hidden;
    };
    endpoint.addEventListener('change',sync);
    sync();
}
