# Microsoft To Do

The **Microsoft To Do** widget shows your To Do lists and their open tasks on the phone. Tap a task to mark it
completed (tap again to undo). The agent reads your lists every two minutes; a task ticked on the phone or in To Do
shows up on the other side at the next reading.

RevBox talks to Microsoft Graph with **your own app registration**, so nobody else's app holds access to your tasks.
Registering it is free and takes about five minutes.

## 1. Register an app in Microsoft Entra

1. Open <https://entra.microsoft.com> (or <https://portal.azure.com>) and sign in with the Microsoft account that
   owns your To Do lists. A personal account (outlook.com, hotmail.com, live.com) works.
2. Go to **App registrations** › **New registration**.
3. Name: `RevBox` (anything you like).
4. Supported account types: **Accounts in any organizational directory and personal Microsoft accounts**.
5. Redirect URI: leave it empty. Click **Register**.
6. On the app's **Overview** page, copy the **Application (client) ID** (a GUID like
   `0f1e2d3c-4b5a-6978-8796-a5b4c3d2e1f0`).
7. Open **Authentication** (or **Authentication (Preview)** › **Settings**) and turn on
   **Allow public client flows**. Save.
8. Open **API permissions** › **Add a permission** › **Microsoft Graph** › **Delegated permissions**, tick
   **Tasks.ReadWrite**, and click **Add permissions**. (`User.Read` may already be there; it can stay.)

There is no client secret: the agent signs in with the device code flow, like a TV app.

## 2. Sign in from RevBox

1. Open the agent's settings (tray icon › Settings) › **General** › **Microsoft To Do**.
2. Turn it on, paste the Application (client) ID, and click **Sign in**.
3. The page shows a link and a code. Open the link, enter the code and sign in with your Microsoft account, then
   accept the permissions.
4. The settings page shows **Signed in** within a few seconds.
5. In the layout editor, add the **Microsoft To Do** widget (Web & data) to a page.

## Widget options

- **Lists**: the names of the lists to show, separated by commas. Empty shows every list.
- **Layout**: *Tabs* shows one list at a time with a tab per list; *All lists* shows them one after another.

## Notes

- Only open tasks are shown. A task ticked on the phone stays visible (struck through) for a few minutes, then leaves.
- Smart lists such as *My Day*, *Important* and *Planned* are views in the To Do app, not lists, so Graph does not
  return them. Important tasks are shown first in each list, marked with a star.
- The sign-in (a refresh token) is kept next to the settings file in `config.json.mstodo.json`, readable only by your
  user. It never reaches the phone, the settings page or the log. **Sign out** deletes it; you can also remove the
  app's access at <https://account.live.com/consent/Manage> (personal accounts) or
  <https://myapps.microsoft.com> (work or school).
- Work or school accounts may need an administrator to allow the app.

## Outlook and Teams (same sign-in)

The same app registration and sign-in can also bring Outlook and Teams to the panel. Both are off by default.

1. In the app registration › **API permissions** › **Add a permission** › **Microsoft Graph** › **Delegated
   permissions**, also tick **Mail.Read** and **Calendars.Read** (for Outlook) and **Presence.Read** (for Teams), and
   click **Add permissions**.
2. A work or school account whose organization does not let users allow apps themselves needs an administrator once:
   **Enterprise applications** › your app › **Permissions** › **Grant admin consent for …** (or the same button on the
   **API permissions** page). The sign-in otherwise ends with "Need admin approval".
3. In RevBox (Settings › General › Microsoft To Do) turn on **Outlook** and/or **Teams presence**, click **Save**, then
   **Sign in** again: the status says *Sign in again* until Microsoft has granted the new permissions.

What you get:

- **Mail widget**: an account named **Outlook** with the inbox's unread count. Only the count is read, never a message.
- **Calendar widgets** (Agenda, Next event…): a calendar named **Outlook** with the next two weeks, each Teams meeting
  with its **Join** button. Read every 2 minutes.
- **Teams widget** (Web & data): your presence (every 30 seconds while the widget is on a page), whether a call is on,
  buttons for the call and the next online meetings. The buttons press Teams' own shortcuts on the computer (Windows):
  Ctrl+Shift+M microphone, Ctrl+Shift+O camera, Ctrl+Shift+K raise hand, Ctrl+Shift+H leave. Teams is brought to the
  front for a moment and the window you were using gets the front back. Microsoft retired Teams' local third-party API in
  2026, so the buttons cannot show whether the microphone is muted.

## My day (same sign-in)

The **My day** widget (Web & data, and the *My day* page template) puts the morning on one card: a greeting, your next
meeting with a big **Join** button, the rest of today and tomorrow, unread Outlook mail, your To Do tasks and your
Teams status. It uses what you already turned on above: calendars for the meetings, **Outlook** for the mail,
**Teams presence** for the status, and the To Do lists for the tasks. Each part can be hidden in the widget's options.

- **Mail**: with the widget's *Mail* option on, the agent also reads the sender, subject and time of up to 15 unread
  inbox messages (never the body), every 2 minutes. *Focused only* hides the Other inbox. A tap opens the message in
  Outlook on the web on the computer.
- **Tasks**: tick a task to complete it, or **+ Add** one to the list chosen in the widget (by default your Tasks list).
- **Changing your Teams status**: turn on *Change my Teams status from the panel* under Settings › General ›
  Microsoft To Do, add the delegated permission **Presence.ReadWrite** to the app registration (and grant admin consent
  again on a work account that needs it), then **Sign in** again. A tap on the status pill then offers Available,
  Busy, Do not disturb, Be right back, Appear away or Reset; the status you pick holds for 8 hours or
  until you reset it.

