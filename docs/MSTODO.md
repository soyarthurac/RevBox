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
