# Purgo catalogs

These data files ship inside each Purgo release. Purgo never downloads lists or scripts at runtime.

| File | What it holds | Arrives in |
|------|---------------|------------|
| `apps.json` | Preinstalled apps: description, category, risk label, defaults for new/used PCs, how to reinstall | M2 |
| `tweaks.json` | Privacy settings: explanation, recommended value, editions/builds, exact registry/service/task actions | M3 |
| `freshpc.json` | Popular free apps with their winget IDs | M5 |

See [CONTRIBUTING.md](../CONTRIBUTING.md) for how to propose an entry.
