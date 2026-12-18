# Health & Clinic production key ring on MonsterASP — 18 Dec 2026

## 0. Current decision (18 Dec 2026, later the same day): deploy without keys

The owner chose not to configure, generate or upload any key or PFX for now. The build was changed so that this is safe and needs no clinic setting on the host. §3–§7 below remain the procedure for later, when records are to be opened there.

**What changed** (`HealthClinicOptions.ProductionKeysMissing`, `ClinicKeyRingPresence`, `ProductionClinicKeyRing.KeysAbsent`):

The three things are now separate:
- `Enabled`: the module is on.
- `RealDataApproved`: real data is approved.
- Keys: whether keys exist on this server.

| Server state | Before | Now |
|---|---|---|
| `RealDataApproved=true`, key ring not configured, or its folder missing or holding no `clinic-key-v*.json` | Startup refused (500.30) | Starts. Records are **locked** (the existing locked mode), with the reason "encryption keys not installed". No certificate, PFX or key is opened. A warning is logged |
| `RealDataApproved=true`, keys on disk and readable (live) | Records open, keys checked at startup | **Unchanged** |
| Keys on disk but unreadable (wrong certificate or password, damaged file) | Startup refused | **Unchanged** (refused) |
| Key ring half-configured, or at a refused location | Startup refused | **Unchanged** (refused) |
| `RealDataApproved=false` | Locked | **Unchanged** |

**Locked means** what `RealDataApproved=false` has always meant (tested since 15 Dec):
- **Open:** overview, settings, readiness, permissions and the access log, for the permitted accounts.
- **Refused for everyone, the Super Admin included, with the message:** board, visits, daily log, students, health profiles, medicines, injuries, sick notes, reports, documents, emergency cards and break-glass. Staff notices and the guardian-notification dispatcher are idle.
- **No plaintext fallback:** the key ring is `UnavailableClinicKeyRing`, so every encryption or decryption throws. Nothing clinical can be stored.

The flag cannot be set from configuration: its setter is internal, so the binder ignores it. It is computed from the disk only.

**On MonsterASP:** deploy the new build. The packaged `appsettings.json` already points at a key folder that does not exist on the host, so no clinic setting is needed. Still set `ConnectionStrings__SchoolDb` and `Database__MigrateOnStartup=false`, and the database must be at the Baseline (§5.4). Do **not** set `HealthClinic__Enabled=false`.

**Trade-off:**
- A server whose key folder is lost or emptied now starts with records locked instead of refusing to start.
- Encrypted data stays encrypted and unreadable, and nothing new is written.
- The startup log and Readiness say why.
- The fix is to restore the same key files from custody, **never** `clinic-keyring init` while encrypted values exist (`docs/erp/sql/HealthClinic_encrypted_values_scan.sql`).

**Package (verified, not deployed):** `E:\noo\_thryd_deploy_artifacts\THRYD_publish_20261218_084045\THRYD_publish_20261218_084045.zip`, SHA-256 `7A202C7AF6282A26E6D1EB4B9B8ACAFB6D84829672C7515B646A950E962012C5`. It has no `App_Data`, `.pfx` or key file. It supersedes `…_080726` and `…_065419`.

**Full suite:** 1,234 passed, 0 failed (18 Dec 08:40).

**Tests:** 4 new tests in `HealthClinicProductionTests`:
- startup wiring as in `Program.cs`, with no key in 5 forms;
- a valid ring is unchanged, and a broken ring is still refused;
- a real web host without keys: THRYD and the module's setup pages work, and clinical pages return 403 with the message;
- a real web host with a valid test ring: records open.

## 1. The failure

`https://thryd.runasp.net` answers **HTTP 500.30**. The startup exception, obtained by the owner from the hosting logs:

```
HealthClinic:KeyRing is configured but its keys cannot be read: The production key ring has no key yet.
  at ProductionClinicKeyRing.Load()            ClinicKeyRings.cs:145
  at ProductionClinicKeyRing.Verify()          ClinicKeyRings.cs:99
  at HealthClinicStartup.Validate()            HealthClinicOptions.cs:171
  at Program.<Main>                            Program.cs:425
```

**Cause:**
- The deployed `appsettings.json` is the repository's own. It sets `HealthClinic:RealDataApproved=true` and a key ring at `C:\Users\user\AppData\Local\THRYD\HealthClinic\production-keyring`, whose certificate sits in `CurrentUser\My`. Both exist only on the THRYD PC.
- With real data approved and a key ring configured, `ClinicKeyRings.Create` builds the production ring. `Validate` then checks every key at startup and fails closed.
- On the host that folder does not exist, so `VersionsOnDisk()` finds no `clinic-key-v*.json` and `Load()` throws.
- This is the first startup check and runs before any database access, so the database played no part in this failure.
- Reproduced locally with the published Release build pointed at a non-existent key folder: same message, same stack.

`HealthClinic:Enabled=false` alone would **not** avoid this, because ring selection depends on `RealDataApproved` and on the key ring being configured, not on `Enabled`.

## 2. Why the code needed a change for MonsterASP

| Requirement of the key ring (before this change) | MonsterASP (help.monsterasp.net) |
|---|---|
| Certificate with private key in a Windows store (`CurrentUser\My` or `LocalMachine\My`) | Shared IIS hosting: the site cannot import a certificate into a store its app pool can use; no store access is documented |
| Key folder outside the application **and** outside its grandparent (the "repository") | "All application files must be inside `/wwwroot`" (File manager). No other writable folder is documented, and `/wwwroot` is the app folder |
| Absolute folder path | The site's absolute physical path is not documented |

So no configuration of the previous code could work there.

### The change (opt-in; with none of the new settings, behaviour is unchanged, as on live)

`Services/HealthClinic/ClinicKeyRings.cs` and `HealthClinicOptions.cs` (`ClinicKeyRingOptions`):

| Setting | Effect |
|---|---|
| `HealthClinic:KeyRing:CertificateFile` | A `.pfx` (PKCS#12) holding the certificate and its private key, loaded **in memory only** (`EphemeralKeySet`: nothing written to a profile or store). It must have the configured `CertificateThumbprint` (pinned), otherwise it is refused. When set, `CertificateStore` is not used |
| `HealthClinic:KeyRing:CertificatePassword` | The `.pfx` password. Supply it **only** as a host environment variable. Error messages never contain it |
| `HealthClinic:KeyRing:AllowInsideApplicationData` | Default `false`. When `true`, the key folder and the `.pfx` may lie **strictly inside the app's `App_Data`**, which is never served, never committed (`App_Data/.gitignore`) and never in the deployment package. `wwwroot`, the app folder itself, `App_Data` itself and every other place inside the app stay refused. Paths may then be relative to the app folder (`App_Data/clinic-keyring`) |

Unchanged:
- **Key creation:** only the `clinic-keyring init|rotate` command creates keys. `init` refuses if any key exists; the application never creates one.
- **Startup:** every key is unwrapped and its key check verified (fail-closed).
- **Cryptography:** RSA-OAEP-SHA256 wrapping, AES-256-GCM, key files and format.

**Tests:** `HealthClinicProductionTests`, 2 new tests with throwaway test certificates in a temporary folder:
- `init` once, refused twice, `status`;
- restart, after which an earlier value decrypts;
- `Validate` reading the ring from the file;
- a wrong password (fixed message, no password), another certificate, a missing file, `wwwroot`, the app root, `App_Data` itself, a relative path escaping `App_Data`, and no opt-in are all refused;
- relative paths work.

Results: the 11 tests of `HealthClinicProductionTests` pass. The full suite passes: **1,230 passed, 0 failed** (18 Dec 08:07; 1,228 + 2). Build: 0 errors, the same 17 warnings.

## 3. Decide first: which key ring the hosted site uses

Run `docs/erp/sql/HealthClinic_encrypted_values_scan.sql` (read-only) on the **hosted** database, then follow the first row that matches:

| Hosted database | Use |
|---|---|
| `EncryptedValues > 0` | **The ring that wrote them**, and nothing else. Find out which (this PC's ring = thumbprint `98592591…8E95`). A new ring cannot read them |
| `EncryptedValues = 0` and the hosted site will hold the **same school's data as live** (live may later be copied there, or back) | **Option A, reuse the existing production ring.** No new key is made, and a database moved between the PC and the host stays readable |
| `EncryptedValues = 0` and the host is a separate system that will never exchange clinic data with live | **Option B, a new ring for the host**, made on a trusted machine that is **not** this development PC |

Checked on 18 Dec 2026 (read-only): **live `SchoolManagementDb` has 0 encrypted values** and the PC's clinic file store has 0 files. No real record has been encrypted with any production key yet; the scan itself works (ClinicDev: 197 synthetic values under v1).

**Either option places a private key on a third-party host.** That is the school's decision, under gate **G1** (hosting location and cross-border transfer of medical data) and gate **G14** (independent cryptographic review, not done). THRYD does not evidence either.

## 4. Preparing the files (offline, by the owner; never in the repository or the package)

Package with this change (verified, not deployed): `E:\noo\_thryd_deploy_artifacts\THRYD_publish_20261218_080726\THRYD_publish_20261218_080726.zip`, SHA-256 `4EA2A73FECBD56C374DFC62BEE59469731445A264751F9755C1C76F5F4576F99`. "The new package" below means its extracted `publish` folder. The earlier package `…_065419` lacks `CertificateFile` support.

### Option A — reuse the existing ring (nothing new is generated)
The custody copy already exists:
- `E:\noo\_thryd_keyring_custody\THRYD-clinic-keyring-98592591416C3BB4960FF17E7220866C80F38E95.pfx`
- `E:\noo\_thryd_keyring_custody\production-keyring\` (`clinic-key-v1.json`)

Check that the pair matches before uploading. `status` reads only and prints versions, never key material. From the extracted new package's folder, in a PowerShell window:

```powershell
$env:HealthClinic__KeyRing__Directory            = 'E:\noo\_thryd_keyring_custody\production-keyring'
$env:HealthClinic__KeyRing__CertificateFile      = 'E:\noo\_thryd_keyring_custody\THRYD-clinic-keyring-98592591416C3BB4960FF17E7220866C80F38E95.pfx'
$env:HealthClinic__KeyRing__CertificateThumbprint = '98592591416C3BB4960FF17E7220866C80F38E95'
$env:HealthClinic__KeyRing__CertificatePassword  = [Runtime.InteropServices.Marshal]::PtrToStringUni([Runtime.InteropServices.Marshal]::SecureStringToGlobalAllocUnicode((Read-Host -AsSecureString 'PFX password')))
.\SchoolManagement.Web.exe clinic-keyring status      # expect: "Versions on disk: 1" and "All versions unwrap … current v1"
Remove-Item Env:HealthClinic__KeyRing__CertificatePassword
```

### Option B — a new ring for the host (on a trusted machine, not this PC; .NET 9 runtime + the new package)

```powershell
# 1. RSA-3072 certificate, exported with its private key to a password-protected PFX, then removed from the store.
$cert = New-SelfSignedCertificate -Subject "CN=THRYD Health Clinic Key Ring (MonsterASP)" -KeyAlgorithm RSA -KeyLength 3072 `
        -KeyExportPolicy Exportable -CertStoreLocation Cert:\CurrentUser\My -NotAfter (Get-Date).AddYears(10)
$pw = Read-Host -AsSecureString 'New PFX password'
New-Item -ItemType Directory -Force D:\THRYD-HostKeyRing\cert, D:\THRYD-HostKeyRing\clinic-keyring | Out-Null
Export-PfxCertificate -Cert $cert -FilePath D:\THRYD-HostKeyRing\cert\thryd-clinic-keyring.pfx -Password $pw | Out-Null
$cert.Thumbprint                                       # write it down: it is the CertificateThumbprint
Remove-Item "Cert:\CurrentUser\My\$($cert.Thumbprint)"
# 2. Create key version 1 ONCE (refused if the folder already holds a key), then check it. Run from the extracted package folder,
#    which must not contain D:\THRYD-HostKeyRing.
$env:HealthClinic__KeyRing__Directory             = 'D:\THRYD-HostKeyRing\clinic-keyring'
$env:HealthClinic__KeyRing__CertificateFile       = 'D:\THRYD-HostKeyRing\cert\thryd-clinic-keyring.pfx'
$env:HealthClinic__KeyRing__CertificateThumbprint = '<thumbprint from step 1>'
$env:HealthClinic__KeyRing__CertificatePassword   = [Runtime.InteropServices.Marshal]::PtrToStringUni([Runtime.InteropServices.Marshal]::SecureStringToGlobalAllocUnicode($pw))
.\SchoolManagement.Web.exe clinic-keyring init        # "Created key version 1 …"
.\SchoolManagement.Web.exe clinic-keyring status      # "All versions unwrap … current v1"
Remove-Item Env:HealthClinic__KeyRing__CertificatePassword
```

**Custody, either option:** keep at least two offline copies of the `.pfx` and the key folder, and keep the password apart from them. They are not in any database backup. Losing the `.pfx`, its password or the key files makes every encrypted value permanently unreadable.

## 5. MonsterASP setup

### 5.1 Files (WebFTP or FTP, inside the site's `/wwwroot`)
```
/wwwroot/App_Data/clinic-keyring/clinic-key-v1.json            (every clinic-key-v*.json of the chosen ring)
/wwwroot/App_Data/clinic-keyring-cert/thryd-clinic-keyring.pfx  (the chosen ring's PFX; any file name)
```

- **Permissions:** the site's app must **read** both. Nothing writes there at run time. Uploads through the site's own FTP or WebFTP belong to the site. The host's ACLs cannot be checked from here; a successful start (§6) proves read access.
- **Deploys:**
  - The deployment package contains no `App_Data`.
  - Git deploy leaves untracked files alone, and `App_Data` is ignored by `App_Data/.gitignore`.
  - If you use MonsterASP's protected-files list, add both paths.
  - **Never run AppInstaller on this site:** it deletes everything in `/wwwroot`.

### 5.2 Environment variables (Control Panel → Websites → the site → Scripting → Environment variables)

| Name | Value |
|---|---|
| `HealthClinic__KeyRing__AllowInsideApplicationData` | `true` |
| `HealthClinic__KeyRing__Directory` | `App_Data/clinic-keyring` |
| `HealthClinic__KeyRing__CertificateFile` | `App_Data/clinic-keyring-cert/thryd-clinic-keyring.pfx` |
| `HealthClinic__KeyRing__CertificateThumbprint` | the chosen ring's 40-hex thumbprint (A: `98592591416C3BB4960FF17E7220866C80F38E95`) |
| `HealthClinic__KeyRing__CertificatePassword` | the `.pfx` password (secret: the panel masks it) |
| `ConnectionStrings__SchoolDb` | the hosted database's connection string (secret) |
| `Database__MigrateOnStartup` | `false` |

These override the packaged `appsettings.json`, which keeps `Enabled=true` and `RealDataApproved=true`. Leave `CertificateStore` unset; it is ignored once `CertificateFile` is set.

### 5.3 The build
The site must run a build **with this change**: the build now on the host has no `CertificateFile` support. Deploying is the owner's step. It is also needed before §6.

### 5.4 The database
The next startup check after the key ring is the pending-migration check. The hosted database must be at `20261218040517_Baseline`: run `Baseline_check_database_state.sql` and expect verdict B. Otherwise follow `docs/erp/MIGRATION_BASELINE_2026-12-18.md` §4, or the site stops with "missing 1 migration(s)".

## 6. Verification after restart

1. Control Panel → the site → **Logs** → tab **ASP.NET Core debug** → Status **Enabled** → **Restart application & reload log**.
   - Expect no exception and "Automatic database migrations are off".
   - A successful start **is** the proof: `Validate` unwrapped every key with the `.pfx` and checked its key check, or it would have stopped.
2. Restart a second time and check again. The keys are read from disk and never created, so the result must be identical.
3. `https://thryd.runasp.net/account/login` must answer 200.
4. Exposure check: `https://thryd.runasp.net/App_Data/clinic-keyring/clinic-key-v1.json` and `…/App_Data/clinic-keyring-cert/thryd-clinic-keyring.pfx` must **not** return the file (expect 404).
5. Set ASP.NET Core debug back to **Disabled**.

## 7. Rollback and recovery

| Situation | Action |
|---|---|
| The site does not start after the setup | Read the stdout log. The message names the cause: file not found, wrong password or damaged file, wrong thumbprint, folder refused, or missing migration. Fix that one setting or file. To get the site up meanwhile, set `HealthClinic__RealDataApproved=false`: records lock, no key is loaded, the startup checks still run, and nothing is deleted. Encrypted values stay readable once the ring works and the switch is back on |
| Key files or the `.pfx` lost from the host (wipe, AppInstaller) | Re-upload **the same** files from custody. **Never run `init` again while any encrypted value exists** (scan script, §3): a new key cannot read old values |
| Password or `.pfx` compromised | Keep the old version so existing values stay readable. A new certificate cannot unwrap the existing key files, and re-wrapping them is not built yet. So: lock records (`RealDataApproved=false`), then plan with IT/DPO |
| Rotation | Offline, with the same `.pfx`: `clinic-keyring rotate` adds `clinic-key-v2.json`, and v1 keeps decrypting. Upload v2 **next to** v1; never delete an older version (re-encryption of old values is not built) |
| Code rollback | The change is opt-in. Without `CertificateFile` / `AllowInsideApplicationData`, the previous store-based behaviour is unchanged |
