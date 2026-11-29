# policies/vex/ — exemptions VEX signées (P15 / T24)

Documents **OpenVEX** qui disent au Risk Gate « cette vulnérabilité **n'affecte pas** TicketFlow ».
Une exemption n'est honorée que si le fichier est **signé par le Security Champion** et vérifié en CI.

| Fichier | Rôle |
|---|---|
| `vex.openvex.json` | Le document OpenVEX (les exemptions). Consommé par `policies/gate/deny.rego`. |
| `vex.openvex.json.bundle` | Signature cosign du document (`cosign sign-blob --bundle`). **À produire par le Champion.** |
| `cosign.pub` | Clé **publique** du Champion = racine de confiance de la CI. **À produire par le Champion.** |

La **clé privée** (`cosign.key`) et son mot de passe vivent dans **Bitwarden**, jamais dans le dépôt.

➡️ Procédure complète (génération de clé, signature, rotation, test de falsification) :
**[`docs/vex-signing.md`](../../docs/vex-signing.md)**.

Tant que `cosign.pub` et `vex.openvex.json.bundle` ne sont pas commités, le job CI `vex-verify`
(`guardian.yml`) échoue volontairement (**fail-closed**) : le Risk Gate reste bloqué jusqu'à ce que
le Security Champion ait signé le VEX.
