const form = document.getElementById('account-create');
const field = key => form.elements.namedItem('Input.Account.' + key);
const toggle = (id, visible) => document.getElementById(id).hidden = !visible;

const profiles = JSON.parse(form.dataset.profiles);
const geoOptions = form.dataset.geo.split(',');
const nfsOptions = form.dataset.nfs.split(',');
const checkbox = key => document.getElementById('Input_Account_' + key);

function syncAccount(event) {
    const changed = [];
    function clearOption(key, label) {
        const control = checkbox(key);
        if (control.checked) changed.push(label);
        control.checked = false;
    }
    const performance = field('Performance').value;
    const premium = performance === 'Premium';
    const kind = field('Kind');
    toggle('premium-kind', premium);
    if (!premium) kind.value = 'StorageV2';
    else if (event?.target === field('Performance'))
        kind.value = field('Preference').value === 'Files' ? 'FileStorage' : 'BlockBlobStorage';

    const profile = profiles.find(p => p.Performance === performance && p.Kind === kind.value);
    if (!profile) return;
    const replication = field('Redundancy');
    for (const option of replication.options)
        option.disabled = !profile.Redundancies.includes(option.value);
    if (!profile.Redundancies.includes(replication.value)) {
        replication.value = profile.Redundancies[0];
        document.getElementById('profile-change').textContent =
            'Redundancy changed to ' + replication.value + ' for ' + profile.Label + '. Check Basics before creating.';
    }
    const geo = geoOptions.includes(replication.value);
    toggle('secondary', geo);
    if (!geo) clearOption('ReadAccess', 'secondary read access');

    const tier = field('Tier');
    toggle('account-tier', profile.Tiers.length > 0);
    for (const option of tier.options)
        option.disabled = profile.Tiers.length ? !profile.Tiers.includes(option.value) : option.value !== '';
    if (!profile.Tiers.includes(tier.value)) tier.value = profile.Tiers[0] ?? '';

    toggle('lake', profile.Lake);
    if (!profile.Lake) clearOption('Hns', 'hierarchical namespace');
    const lake = checkbox('Hns').checked;
    toggle('protocols', lake);
    const protection = lake ? profile.Hierarchical : profile.Flat;
    const available = {
        blob: protection.Blobs,
        file: protection.Files,
        tracking: protection.Tracking,
        restore: protection.Restore
    };
    for (const region of form.querySelectorAll('[data-protection]')) {
        region.hidden = !available[region.dataset.protection];
        for (const input of region.querySelectorAll('input')) {
            if (input.type !== 'hidden') input.disabled = !!input.closest('[data-protection][hidden]');
        }
    }
    if (!lake) clearOption('Sftp', 'SFTP');
    const nfs = checkbox('Nfs');
    nfs.disabled = !lake || !nfsOptions.includes(replication.value);
    if (nfs.disabled) clearOption('Nfs', 'Blob NFS v3');
    toggle('replication-policy', profile.BlobPolicy && !lake);
    if (!profile.BlobPolicy || lake) clearOption('CrossTenant', 'cross-tenant replication');
    toggle('copy-scope', profile.BlobPolicy);
    if (!profile.BlobPolicy && field('CopyScope').value !== 'All') {
        changed.push('copy restriction');
        field('CopyScope').value = 'All';
    }

    const blobs = profile.BlobPolicy;
    toggle('blob-policy', blobs);
    toggle('files-only', !blobs);
    toggle('anonymous', blobs);
    const soft = document.getElementById('soft');
    if (!blobs) {
        document.getElementById('Input_Account_Anonymous').checked = false;
        soft.checked = false;
    }
    toggle('days', soft.checked);
    const days = field('BlobDays');
    if (changed.length) {
        document.getElementById('profile-change').textContent =
            'Cleared incompatible settings: ' + changed.join(', ') + '. Check the account before creating.';
    }
    days.disabled = !soft.checked;
    if (soft.checked && !days.value) days.value = '7';
}
const accountName = form.elements.namedItem('Input.Name');
accountName.addEventListener('input', () => {
    const valid = /^[a-z0-9]{3,24}$/.test(accountName.value);
    accountName.setAttribute('aria-invalid', String(!valid));
    document.getElementById('name-help').textContent = valid
        ? 'Availability is checked only in this simulator at review.'
        : 'Use 3–24 lowercase letters or digits.';
});
form.addEventListener('change', syncAccount);
syncAccount();
