<!-- translated from docs/client-install.md @ d55f7127b9f42848 – edit the German source, not this file -->

# Setting up a child's PC (guide for parents)

Duration: approx. 5 minutes. You need the child's PC and the **Administrator account** on this PC.

## Check beforehand

- **The child has their own Windows account**, which is **not an administrator**. In the installer, you can convert an
  admin child account into a standard account by ticking a box.
- You know the password of an **Administrator account** on the PC (e.g. your own account). The child must not know it.
- Recommended: Remove Microsoft Family restrictions for the child in Windows settings so that the two systems do not
  interfere with each other.

## Installation

1. Log in to the child's PC with the **Administrator account**, not with the child's account.
2. Open the PaCo website → **Devices** → **Download installer**.
   The file already contains the server address and a one-time pairing code (valid for 24 hours).
3. Start `PaCo-Setup.exe` and answer the Windows prompt “Allow changes?” with **Yes**.
   If “Windows protected your PC” appears: **More info → Run anyway**.
4. Click **Connect**.
5. For each Windows account, select which child it belongs to, or choose “no child” for adults.
6. **Security check**: PaCo checks whether the child account is a standard account, whether admin accounts have passwords,
   whether antivirus, firewall and SmartScreen are running, etc. By ticking “Automatically apply recommended fixes”, PaCo
   fixes what it can itself. **Please handle red dots without automatic fixes yourself**, especially setting a password
   for each admin account.
7. **Install**. Done.

Afterwards, set up the ntfy app under **Mobile notifications** on the website so that alerts arrive on your phone immediately.

The rules apply immediately to all logged-in children and from the next login onwards to all others.

## What the child sees

- A shield icon in the system tray at the bottom right. Hovering over it with the mouse shows the remaining time.
- Notifications 10, 5 and 1 minute before expiry.
- When time expires, depending on the setting:
  - **Lock screen**: The sound turns off and a black screen appears. It can only be continued with an unlock code from
    the parents or with extra time via the website. The child can also log out there.
  - **Log out**: The sound turns off and the child is logged out. If they log back in, they have 60 seconds to enter
    an unlock code.

## Unlock code

On the website for the child: **Unlock code → Select duration → Generate**. You tell the child the 10-digit code,
for example over the phone. It is valid only today, only for this child and only once, and it works **even without internet** on
the PC. After 5 incorrect entries, input is blocked for a few minutes.

## Update / Remove

- **Update**: Start the new installer in the admin account and select **Update**. All settings are retained.
- **Remove**: First select **Devices → Remove device** on the website. Then remove it on the PC in the admin account under
  *Settings → Apps → PaCo Child Protection → Uninstall*.

## Tips for more security

- Set a **BIOS/UEFI password** and disable booting from USB. Otherwise, a technically savvy child could change the clock
  in the BIOS or start another system.
- No child knows the password of the administrator account.
- On the website under **Rules → Internet**, enable the option “Block other browsers”.
