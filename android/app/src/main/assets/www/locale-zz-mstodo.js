'use strict';
// RevBox interface translations for the To Do widget (Microsoft To Do) and its settings (docs/MSTODO.md). See
// docs/DEVELOPMENT.md for the locale checks.
// Loads after locale-zz-night.js and uses its deep merge (check-release.py parses the literal below).
window.RevBoxLocaleData = Object.assign(pbNightMerge(window.RevBoxLocaleData || {}, {
  "en": {
    "strings": {
      "s.mstodo.title": "Microsoft To Do",
      "s.mstodo.enable": "Connect Microsoft To Do (for the To Do widget)",
      "s.mstodo.hint": "The agent reads your lists and their open tasks every 2 minutes, only while a To Do widget is on a page, and marks a task completed when you tap it on the phone. Register a free app of your own in Microsoft Entra, paste its Application (client) ID here, click Save, then Sign in. The sign-in stays on this computer: it never reaches the phone, this page or the log. Step by step: docs/MSTODO.md.",
      "s.mstodo.clientId": "Application (client) ID",
      "s.mstodo.signIn": "Sign in",
      "s.mstodo.signOut": "Sign out",
      "s.mstodo.signedIn": "Signed in.",
      "s.mstodo.signedOut": "Not signed in.",
      "s.mstodo.code": "Open {url} and enter the code {code}",
      "s.mstodo.waiting": "Waiting for you to sign in…",
      "w.mstodo.title": "To Do",
      "w.mstodo.turnOn": "Turn on Microsoft To Do in Settings › General",
      "w.mstodo.signIn": "Sign in to Microsoft To Do in Settings › General",
      "w.mstodo.none": "No open tasks",
      "w.mstodo.noLists": "No lists to show",
      "w.mstodo.failed": "Could not change the task"
    }
  },
  "tr": {
    "strings": {
      "s.mstodo.title": "Microsoft To Do",
      "s.mstodo.enable": "Microsoft To Do'yu bağla (To Do widget'ı için)",
      "s.mstodo.hint": "Ajan, listelerinizi ve açık görevlerini 2 dakikada bir, yalnızca bir sayfada To Do widget'ı varken okur ve telefonda dokunduğunuz görevi tamamlandı olarak işaretler. Microsoft Entra'da kendinize ait ücretsiz bir uygulama kaydedin, Uygulama (istemci) kimliğini buraya yapıştırın, Kaydet'e ve ardından Oturum aç'a tıklayın. Oturum bu bilgisayarda kalır: telefona, bu sayfaya veya günlüğe asla gitmez. Adım adım: docs/MSTODO.md.",
      "s.mstodo.clientId": "Uygulama (istemci) kimliği",
      "s.mstodo.signIn": "Oturum aç",
      "s.mstodo.signOut": "Oturumu kapat",
      "s.mstodo.signedIn": "Oturum açıldı.",
      "s.mstodo.signedOut": "Oturum açılmadı.",
      "s.mstodo.code": "{url} adresini açın ve {code} kodunu girin",
      "s.mstodo.waiting": "Oturum açmanız bekleniyor…",
      "w.mstodo.title": "Yapılacaklar",
      "w.mstodo.turnOn": "Ayarlar › Genel'den Microsoft To Do'yu açın",
      "w.mstodo.signIn": "Ayarlar › Genel'den Microsoft To Do'da oturum açın",
      "w.mstodo.none": "Açık görev yok",
      "w.mstodo.noLists": "Gösterilecek liste yok",
      "w.mstodo.failed": "Görev değiştirilemedi"
    },
    "catalog": {
      "Microsoft To Do": "Microsoft To Do",
      "Your Microsoft To Do lists and their open tasks; tap a task to mark it completed (needs your own app registration and a sign-in, see docs/MSTODO.md).": "Microsoft To Do listeleriniz ve açık görevleri; tamamlandı olarak işaretlemek için bir göreve dokunun (kendi uygulama kaydınız ve oturum açma gerekir, bkz. docs/MSTODO.md).",
      "Lists to show, by name, separated by commas (empty = all)": "Gösterilecek listeler, ada göre, virgülle ayrılmış (boş = tümü)",
      "Layout": "Düzen",
      "One list at a time, with tabs": "Sekmelerle, bir seferde bir liste",
      "Every list, one after another": "Tüm listeler, art arda"
    }
  },
  "de": {
    "strings": {
      "s.mstodo.title": "Microsoft To Do",
      "s.mstodo.enable": "Microsoft To Do verbinden (für das To-Do-Widget)",
      "s.mstodo.hint": "Der Agent liest alle 2 Minuten deine Listen und ihre offenen Aufgaben, nur solange ein To-Do-Widget auf einer Seite ist, und markiert eine Aufgabe als erledigt, wenn du sie auf dem Telefon antippst. Registriere eine eigene kostenlose App in Microsoft Entra, füge hier ihre Anwendungs-ID (Client-ID) ein, klicke auf Speichern und dann auf Anmelden. Die Anmeldung bleibt auf diesem Computer: Sie erreicht nie das Telefon, diese Seite oder das Protokoll. Schritt für Schritt: docs/MSTODO.md.",
      "s.mstodo.clientId": "Anwendungs-ID (Client-ID)",
      "s.mstodo.signIn": "Anmelden",
      "s.mstodo.signOut": "Abmelden",
      "s.mstodo.signedIn": "Angemeldet.",
      "s.mstodo.signedOut": "Nicht angemeldet.",
      "s.mstodo.code": "Öffne {url} und gib den Code {code} ein",
      "s.mstodo.waiting": "Warte auf deine Anmeldung…",
      "w.mstodo.title": "Aufgaben",
      "w.mstodo.turnOn": "Schalte Microsoft To Do unter Einstellungen › Allgemein ein",
      "w.mstodo.signIn": "Melde dich unter Einstellungen › Allgemein bei Microsoft To Do an",
      "w.mstodo.none": "Keine offenen Aufgaben",
      "w.mstodo.noLists": "Keine Listen anzuzeigen",
      "w.mstodo.failed": "Die Aufgabe konnte nicht geändert werden"
    },
    "catalog": {
      "Microsoft To Do": "Microsoft To Do",
      "Your Microsoft To Do lists and their open tasks; tap a task to mark it completed (needs your own app registration and a sign-in, see docs/MSTODO.md).": "Deine Microsoft-To-Do-Listen und ihre offenen Aufgaben; tippe auf eine Aufgabe, um sie als erledigt zu markieren (braucht eine eigene App-Registrierung und eine Anmeldung, siehe docs/MSTODO.md).",
      "Lists to show, by name, separated by commas (empty = all)": "Anzuzeigende Listen, nach Name, durch Kommas getrennt (leer = alle)",
      "Layout": "Layout",
      "One list at a time, with tabs": "Eine Liste nach der anderen, mit Tabs",
      "Every list, one after another": "Alle Listen untereinander"
    }
  },
  "fr": {
    "strings": {
      "s.mstodo.title": "Microsoft To Do",
      "s.mstodo.enable": "Connecter Microsoft To Do (pour le widget To Do)",
      "s.mstodo.hint": "L’agent lit vos listes et leurs tâches ouvertes toutes les 2 minutes, seulement tant qu’un widget To Do est sur une page, et marque une tâche comme terminée quand vous la touchez sur le téléphone. Enregistrez une application gratuite à vous dans Microsoft Entra, collez ici son ID d’application (client), cliquez sur Enregistrer puis sur Se connecter. La connexion reste sur cet ordinateur : elle n’atteint jamais le téléphone, cette page ni le journal. Pas à pas : docs/MSTODO.md.",
      "s.mstodo.clientId": "ID d’application (client)",
      "s.mstodo.signIn": "Se connecter",
      "s.mstodo.signOut": "Se déconnecter",
      "s.mstodo.signedIn": "Connecté.",
      "s.mstodo.signedOut": "Non connecté.",
      "s.mstodo.code": "Ouvrez {url} et saisissez le code {code}",
      "s.mstodo.waiting": "En attente de votre connexion…",
      "w.mstodo.title": "Tâches",
      "w.mstodo.turnOn": "Activez Microsoft To Do dans Réglages › Général",
      "w.mstodo.signIn": "Connectez-vous à Microsoft To Do dans Réglages › Général",
      "w.mstodo.none": "Aucune tâche ouverte",
      "w.mstodo.noLists": "Aucune liste à afficher",
      "w.mstodo.failed": "Impossible de modifier la tâche"
    },
    "catalog": {
      "Microsoft To Do": "Microsoft To Do",
      "Your Microsoft To Do lists and their open tasks; tap a task to mark it completed (needs your own app registration and a sign-in, see docs/MSTODO.md).": "Vos listes Microsoft To Do et leurs tâches ouvertes ; touchez une tâche pour la marquer comme terminée (nécessite votre propre inscription d’application et une connexion, voir docs/MSTODO.md).",
      "Lists to show, by name, separated by commas (empty = all)": "Listes à afficher, par nom, séparées par des virgules (vide = toutes)",
      "Layout": "Disposition",
      "One list at a time, with tabs": "Une liste à la fois, avec des onglets",
      "Every list, one after another": "Toutes les listes, l’une après l’autre"
    }
  },
  "es": {
    "strings": {
      "s.mstodo.title": "Microsoft To Do",
      "s.mstodo.enable": "Conectar Microsoft To Do (para el widget To Do)",
      "s.mstodo.hint": "El agente lee tus listas y sus tareas pendientes cada 2 minutos, solo mientras haya un widget To Do en una página, y marca una tarea como completada cuando la tocas en el teléfono. Registra una app gratuita propia en Microsoft Entra, pega aquí su Id. de aplicación (cliente), pulsa Guardar y luego Iniciar sesión. La sesión se queda en este ordenador: nunca llega al teléfono, a esta página ni al registro. Paso a paso: docs/MSTODO.md.",
      "s.mstodo.clientId": "Id. de aplicación (cliente)",
      "s.mstodo.signIn": "Iniciar sesión",
      "s.mstodo.signOut": "Cerrar sesión",
      "s.mstodo.signedIn": "Sesión iniciada.",
      "s.mstodo.signedOut": "Sin iniciar sesión.",
      "s.mstodo.code": "Abre {url} e introduce el código {code}",
      "s.mstodo.waiting": "Esperando a que inicies sesión…",
      "w.mstodo.title": "Tareas",
      "w.mstodo.turnOn": "Activa Microsoft To Do en Ajustes › General",
      "w.mstodo.signIn": "Inicia sesión en Microsoft To Do en Ajustes › General",
      "w.mstodo.none": "No hay tareas pendientes",
      "w.mstodo.noLists": "No hay listas que mostrar",
      "w.mstodo.failed": "No se pudo cambiar la tarea"
    },
    "catalog": {
      "Microsoft To Do": "Microsoft To Do",
      "Your Microsoft To Do lists and their open tasks; tap a task to mark it completed (needs your own app registration and a sign-in, see docs/MSTODO.md).": "Tus listas de Microsoft To Do y sus tareas pendientes; toca una tarea para marcarla como completada (necesita tu propio registro de app y un inicio de sesión, ver docs/MSTODO.md).",
      "Lists to show, by name, separated by commas (empty = all)": "Listas que mostrar, por nombre, separadas por comas (vacío = todas)",
      "Layout": "Diseño",
      "One list at a time, with tabs": "Una lista a la vez, con pestañas",
      "Every list, one after another": "Todas las listas, una tras otra"
    }
  },
  "it": {
    "strings": {
      "s.mstodo.title": "Microsoft To Do",
      "s.mstodo.enable": "Collega Microsoft To Do (per il widget To Do)",
      "s.mstodo.hint": "L’agente legge i tuoi elenchi e le loro attività aperte ogni 2 minuti, solo finché un widget To Do è su una pagina, e segna un’attività come completata quando la tocchi sul telefono. Registra un’app gratuita tua in Microsoft Entra, incolla qui il suo ID applicazione (client), fai clic su Salva e poi su Accedi. L’accesso resta su questo computer: non raggiunge mai il telefono, questa pagina o il registro. Passo per passo: docs/MSTODO.md.",
      "s.mstodo.clientId": "ID applicazione (client)",
      "s.mstodo.signIn": "Accedi",
      "s.mstodo.signOut": "Esci",
      "s.mstodo.signedIn": "Accesso eseguito.",
      "s.mstodo.signedOut": "Accesso non eseguito.",
      "s.mstodo.code": "Apri {url} e inserisci il codice {code}",
      "s.mstodo.waiting": "In attesa del tuo accesso…",
      "w.mstodo.title": "Attività",
      "w.mstodo.turnOn": "Attiva Microsoft To Do in Impostazioni › Generali",
      "w.mstodo.signIn": "Accedi a Microsoft To Do in Impostazioni › Generali",
      "w.mstodo.none": "Nessuna attività aperta",
      "w.mstodo.noLists": "Nessun elenco da mostrare",
      "w.mstodo.failed": "Impossibile modificare l’attività"
    },
    "catalog": {
      "Microsoft To Do": "Microsoft To Do",
      "Your Microsoft To Do lists and their open tasks; tap a task to mark it completed (needs your own app registration and a sign-in, see docs/MSTODO.md).": "I tuoi elenchi di Microsoft To Do e le loro attività aperte; tocca un’attività per segnarla come completata (richiede una tua registrazione dell’app e un accesso, vedi docs/MSTODO.md).",
      "Lists to show, by name, separated by commas (empty = all)": "Elenchi da mostrare, per nome, separati da virgole (vuoto = tutti)",
      "Layout": "Disposizione",
      "One list at a time, with tabs": "Un elenco alla volta, con schede",
      "Every list, one after another": "Tutti gli elenchi, uno dopo l’altro"
    }
  },
  "pt": {
    "strings": {
      "s.mstodo.title": "Microsoft To Do",
      "s.mstodo.enable": "Ligar o Microsoft To Do (para o widget To Do)",
      "s.mstodo.hint": "O agente lê as suas listas e as tarefas abertas a cada 2 minutos, só enquanto houver um widget To Do numa página, e marca uma tarefa como concluída quando lhe toca no telemóvel. Registe uma app gratuita sua no Microsoft Entra, cole aqui o ID da aplicação (cliente), clique em Guardar e depois em Iniciar sessão. A sessão fica neste computador: nunca chega ao telemóvel, a esta página nem ao registo. Passo a passo: docs/MSTODO.md.",
      "s.mstodo.clientId": "ID da aplicação (cliente)",
      "s.mstodo.signIn": "Iniciar sessão",
      "s.mstodo.signOut": "Terminar sessão",
      "s.mstodo.signedIn": "Sessão iniciada.",
      "s.mstodo.signedOut": "Sessão não iniciada.",
      "s.mstodo.code": "Abra {url} e introduza o código {code}",
      "s.mstodo.waiting": "À espera de que inicie sessão…",
      "w.mstodo.title": "Tarefas",
      "w.mstodo.turnOn": "Ative o Microsoft To Do em Definições › Geral",
      "w.mstodo.signIn": "Inicie sessão no Microsoft To Do em Definições › Geral",
      "w.mstodo.none": "Sem tarefas abertas",
      "w.mstodo.noLists": "Sem listas para mostrar",
      "w.mstodo.failed": "Não foi possível alterar a tarefa"
    },
    "catalog": {
      "Microsoft To Do": "Microsoft To Do",
      "Your Microsoft To Do lists and their open tasks; tap a task to mark it completed (needs your own app registration and a sign-in, see docs/MSTODO.md).": "As suas listas do Microsoft To Do e as tarefas abertas; toque numa tarefa para a marcar como concluída (requer o seu próprio registo de app e um início de sessão, ver docs/MSTODO.md).",
      "Lists to show, by name, separated by commas (empty = all)": "Listas a mostrar, por nome, separadas por vírgulas (vazio = todas)",
      "Layout": "Disposição",
      "One list at a time, with tabs": "Uma lista de cada vez, com separadores",
      "Every list, one after another": "Todas as listas, uma após outra"
    }
  },
  "pt-BR": {
    "strings": {
      "s.mstodo.title": "Microsoft To Do",
      "s.mstodo.enable": "Conectar o Microsoft To Do (para o widget To Do)",
      "s.mstodo.hint": "O agente lê suas listas e as tarefas abertas a cada 2 minutos, só enquanto houver um widget To Do em uma página, e marca uma tarefa como concluída quando você toca nela no celular. Registre um app gratuito seu no Microsoft Entra, cole aqui o ID do aplicativo (cliente), clique em Salvar e depois em Entrar. O login fica neste computador: nunca chega ao celular, a esta página nem ao log. Passo a passo: docs/MSTODO.md.",
      "s.mstodo.clientId": "ID do aplicativo (cliente)",
      "s.mstodo.signIn": "Entrar",
      "s.mstodo.signOut": "Sair",
      "s.mstodo.signedIn": "Conectado.",
      "s.mstodo.signedOut": "Não conectado.",
      "s.mstodo.code": "Abra {url} e digite o código {code}",
      "s.mstodo.waiting": "Aguardando você entrar…",
      "w.mstodo.title": "Tarefas",
      "w.mstodo.turnOn": "Ative o Microsoft To Do em Configurações › Geral",
      "w.mstodo.signIn": "Entre no Microsoft To Do em Configurações › Geral",
      "w.mstodo.none": "Nenhuma tarefa aberta",
      "w.mstodo.noLists": "Nenhuma lista para mostrar",
      "w.mstodo.failed": "Não foi possível alterar a tarefa"
    },
    "catalog": {
      "Microsoft To Do": "Microsoft To Do",
      "Your Microsoft To Do lists and their open tasks; tap a task to mark it completed (needs your own app registration and a sign-in, see docs/MSTODO.md).": "Suas listas do Microsoft To Do e as tarefas abertas; toque em uma tarefa para marcá-la como concluída (requer seu próprio registro de app e um login, veja docs/MSTODO.md).",
      "Lists to show, by name, separated by commas (empty = all)": "Listas a mostrar, por nome, separadas por vírgulas (vazio = todas)",
      "Layout": "Layout",
      "One list at a time, with tabs": "Uma lista por vez, com abas",
      "Every list, one after another": "Todas as listas, uma após a outra"
    }
  },
  "ro": {
    "strings": {
      "s.mstodo.title": "Microsoft To Do",
      "s.mstodo.enable": "Conectează Microsoft To Do (pentru widgetul To Do)",
      "s.mstodo.hint": "Agentul citește listele tale și sarcinile lor deschise la fiecare 2 minute, doar cât timp un widget To Do este pe o pagină, și marchează o sarcină ca finalizată când o atingi pe telefon. Înregistrează o aplicație gratuită proprie în Microsoft Entra, lipește aici ID-ul aplicației (client), apasă Salvează, apoi Conectare. Conectarea rămâne pe acest computer: nu ajunge niciodată pe telefon, pe această pagină sau în jurnal. Pas cu pas: docs/MSTODO.md.",
      "s.mstodo.clientId": "ID-ul aplicației (client)",
      "s.mstodo.signIn": "Conectare",
      "s.mstodo.signOut": "Deconectare",
      "s.mstodo.signedIn": "Conectat.",
      "s.mstodo.signedOut": "Neconectat.",
      "s.mstodo.code": "Deschide {url} și introdu codul {code}",
      "s.mstodo.waiting": "Se așteaptă conectarea ta…",
      "w.mstodo.title": "Sarcini",
      "w.mstodo.turnOn": "Activează Microsoft To Do din Setări › General",
      "w.mstodo.signIn": "Conectează-te la Microsoft To Do din Setări › General",
      "w.mstodo.none": "Nicio sarcină deschisă",
      "w.mstodo.noLists": "Nicio listă de afișat",
      "w.mstodo.failed": "Sarcina nu a putut fi modificată"
    },
    "catalog": {
      "Microsoft To Do": "Microsoft To Do",
      "Your Microsoft To Do lists and their open tasks; tap a task to mark it completed (needs your own app registration and a sign-in, see docs/MSTODO.md).": "Listele tale Microsoft To Do și sarcinile lor deschise; atinge o sarcină ca să o marchezi finalizată (necesită o înregistrare de aplicație proprie și o conectare, vezi docs/MSTODO.md).",
      "Lists to show, by name, separated by commas (empty = all)": "Liste de afișat, după nume, separate prin virgule (gol = toate)",
      "Layout": "Aspect",
      "One list at a time, with tabs": "O listă pe rând, cu file",
      "Every list, one after another": "Toate listele, una după alta"
    }
  },
  "nl": {
    "strings": {
      "s.mstodo.title": "Microsoft To Do",
      "s.mstodo.enable": "Microsoft To Do koppelen (voor de To Do-widget)",
      "s.mstodo.hint": "De agent leest elke 2 minuten je lijsten en hun open taken, alleen zolang er een To Do-widget op een pagina staat, en markeert een taak als voltooid als je erop tikt op de telefoon. Registreer een eigen gratis app in Microsoft Entra, plak hier de toepassings-id (client-id), klik op Opslaan en daarna op Aanmelden. De aanmelding blijft op deze computer: ze bereikt nooit de telefoon, deze pagina of het logboek. Stap voor stap: docs/MSTODO.md.",
      "s.mstodo.clientId": "Toepassings-id (client-id)",
      "s.mstodo.signIn": "Aanmelden",
      "s.mstodo.signOut": "Afmelden",
      "s.mstodo.signedIn": "Aangemeld.",
      "s.mstodo.signedOut": "Niet aangemeld.",
      "s.mstodo.code": "Open {url} en voer de code {code} in",
      "s.mstodo.waiting": "Wachten tot je je aanmeldt…",
      "w.mstodo.title": "Taken",
      "w.mstodo.turnOn": "Zet Microsoft To Do aan in Instellingen › Algemeen",
      "w.mstodo.signIn": "Meld je aan bij Microsoft To Do in Instellingen › Algemeen",
      "w.mstodo.none": "Geen open taken",
      "w.mstodo.noLists": "Geen lijsten om te tonen",
      "w.mstodo.failed": "De taak kon niet worden gewijzigd"
    },
    "catalog": {
      "Microsoft To Do": "Microsoft To Do",
      "Your Microsoft To Do lists and their open tasks; tap a task to mark it completed (needs your own app registration and a sign-in, see docs/MSTODO.md).": "Je Microsoft To Do-lijsten en hun open taken; tik op een taak om die als voltooid te markeren (vereist een eigen app-registratie en een aanmelding, zie docs/MSTODO.md).",
      "Lists to show, by name, separated by commas (empty = all)": "Te tonen lijsten, op naam, gescheiden door komma’s (leeg = alle)",
      "Layout": "Indeling",
      "One list at a time, with tabs": "Eén lijst tegelijk, met tabbladen",
      "Every list, one after another": "Alle lijsten, na elkaar"
    }
  },
  "pl": {
    "strings": {
      "s.mstodo.title": "Microsoft To Do",
      "s.mstodo.enable": "Połącz Microsoft To Do (dla widżetu To Do)",
      "s.mstodo.hint": "Agent co 2 minuty odczytuje Twoje listy i ich otwarte zadania, tylko gdy widżet To Do jest na stronie, i oznacza zadanie jako ukończone, gdy dotkniesz go na telefonie. Zarejestruj własną bezpłatną aplikację w Microsoft Entra, wklej tu jej identyfikator aplikacji (klienta), kliknij Zapisz, a potem Zaloguj. Logowanie zostaje na tym komputerze: nigdy nie trafia na telefon, na tę stronę ani do dziennika. Krok po kroku: docs/MSTODO.md.",
      "s.mstodo.clientId": "Identyfikator aplikacji (klienta)",
      "s.mstodo.signIn": "Zaloguj",
      "s.mstodo.signOut": "Wyloguj",
      "s.mstodo.signedIn": "Zalogowano.",
      "s.mstodo.signedOut": "Nie zalogowano.",
      "s.mstodo.code": "Otwórz {url} i wpisz kod {code}",
      "s.mstodo.waiting": "Czekam, aż się zalogujesz…",
      "w.mstodo.title": "Zadania",
      "w.mstodo.turnOn": "Włącz Microsoft To Do w Ustawienia › Ogólne",
      "w.mstodo.signIn": "Zaloguj się do Microsoft To Do w Ustawienia › Ogólne",
      "w.mstodo.none": "Brak otwartych zadań",
      "w.mstodo.noLists": "Brak list do pokazania",
      "w.mstodo.failed": "Nie udało się zmienić zadania"
    },
    "catalog": {
      "Microsoft To Do": "Microsoft To Do",
      "Your Microsoft To Do lists and their open tasks; tap a task to mark it completed (needs your own app registration and a sign-in, see docs/MSTODO.md).": "Twoje listy Microsoft To Do i ich otwarte zadania; dotknij zadania, aby oznaczyć je jako ukończone (wymaga własnej rejestracji aplikacji i zalogowania, zobacz docs/MSTODO.md).",
      "Lists to show, by name, separated by commas (empty = all)": "Listy do pokazania, według nazwy, oddzielone przecinkami (puste = wszystkie)",
      "Layout": "Układ",
      "One list at a time, with tabs": "Jedna lista naraz, z kartami",
      "Every list, one after another": "Wszystkie listy, jedna po drugiej"
    }
  },
  "ru": {
    "strings": {
      "s.mstodo.title": "Microsoft To Do",
      "s.mstodo.enable": "Подключить Microsoft To Do (для виджета To Do)",
      "s.mstodo.hint": "Агент каждые 2 минуты читает ваши списки и их открытые задачи, только пока виджет To Do есть на странице, и отмечает задачу выполненной, когда вы касаетесь её на телефоне. Зарегистрируйте собственное бесплатное приложение в Microsoft Entra, вставьте сюда его идентификатор приложения (клиента), нажмите «Сохранить», затем «Войти». Вход остаётся на этом компьютере: он никогда не попадает на телефон, на эту страницу или в журнал. Пошагово: docs/MSTODO.md.",
      "s.mstodo.clientId": "Идентификатор приложения (клиента)",
      "s.mstodo.signIn": "Войти",
      "s.mstodo.signOut": "Выйти",
      "s.mstodo.signedIn": "Вход выполнен.",
      "s.mstodo.signedOut": "Вход не выполнен.",
      "s.mstodo.code": "Откройте {url} и введите код {code}",
      "s.mstodo.waiting": "Ожидание входа…",
      "w.mstodo.title": "Задачи",
      "w.mstodo.turnOn": "Включите Microsoft To Do в Настройки › Общие",
      "w.mstodo.signIn": "Войдите в Microsoft To Do в Настройки › Общие",
      "w.mstodo.none": "Нет открытых задач",
      "w.mstodo.noLists": "Нет списков для показа",
      "w.mstodo.failed": "Не удалось изменить задачу"
    },
    "catalog": {
      "Microsoft To Do": "Microsoft To Do",
      "Your Microsoft To Do lists and their open tasks; tap a task to mark it completed (needs your own app registration and a sign-in, see docs/MSTODO.md).": "Ваши списки Microsoft To Do и их открытые задачи; коснитесь задачи, чтобы отметить её выполненной (нужны собственная регистрация приложения и вход, см. docs/MSTODO.md).",
      "Lists to show, by name, separated by commas (empty = all)": "Показываемые списки, по названию, через запятую (пусто = все)",
      "Layout": "Макет",
      "One list at a time, with tabs": "По одному списку, с вкладками",
      "Every list, one after another": "Все списки, один за другим"
    }
  },
  "el": {
    "strings": {
      "s.mstodo.title": "Microsoft To Do",
      "s.mstodo.enable": "Σύνδεση του Microsoft To Do (για το γραφικό στοιχείο To Do)",
      "s.mstodo.hint": "Ο agent διαβάζει τις λίστες σας και τις ανοιχτές εργασίες τους κάθε 2 λεπτά, μόνο όσο υπάρχει γραφικό στοιχείο To Do σε μια σελίδα, και σημειώνει μια εργασία ως ολοκληρωμένη όταν την πατάτε στο τηλέφωνο. Καταχωρίστε μια δική σας δωρεάν εφαρμογή στο Microsoft Entra, επικολλήστε εδώ το αναγνωριστικό εφαρμογής (πελάτη), πατήστε Αποθήκευση και μετά Σύνδεση. Η σύνδεση μένει σε αυτόν τον υπολογιστή: δεν φτάνει ποτέ στο τηλέφωνο, σε αυτή τη σελίδα ή στο αρχείο καταγραφής. Βήμα βήμα: docs/MSTODO.md.",
      "s.mstodo.clientId": "Αναγνωριστικό εφαρμογής (πελάτη)",
      "s.mstodo.signIn": "Σύνδεση",
      "s.mstodo.signOut": "Αποσύνδεση",
      "s.mstodo.signedIn": "Συνδεθήκατε.",
      "s.mstodo.signedOut": "Δεν έχετε συνδεθεί.",
      "s.mstodo.code": "Ανοίξτε το {url} και πληκτρολογήστε τον κωδικό {code}",
      "s.mstodo.waiting": "Αναμονή για τη σύνδεσή σας…",
      "w.mstodo.title": "Εργασίες",
      "w.mstodo.turnOn": "Ενεργοποιήστε το Microsoft To Do στις Ρυθμίσεις › Γενικά",
      "w.mstodo.signIn": "Συνδεθείτε στο Microsoft To Do στις Ρυθμίσεις › Γενικά",
      "w.mstodo.none": "Καμία ανοιχτή εργασία",
      "w.mstodo.noLists": "Καμία λίστα για εμφάνιση",
      "w.mstodo.failed": "Δεν ήταν δυνατή η αλλαγή της εργασίας"
    },
    "catalog": {
      "Microsoft To Do": "Microsoft To Do",
      "Your Microsoft To Do lists and their open tasks; tap a task to mark it completed (needs your own app registration and a sign-in, see docs/MSTODO.md).": "Οι λίστες σας στο Microsoft To Do και οι ανοιχτές εργασίες τους· πατήστε μια εργασία για να τη σημειώσετε ως ολοκληρωμένη (χρειάζεται δική σας καταχώριση εφαρμογής και σύνδεση, δείτε docs/MSTODO.md).",
      "Lists to show, by name, separated by commas (empty = all)": "Λίστες για εμφάνιση, κατά όνομα, χωρισμένες με κόμματα (κενό = όλες)",
      "Layout": "Διάταξη",
      "One list at a time, with tabs": "Μία λίστα τη φορά, με καρτέλες",
      "Every list, one after another": "Όλες οι λίστες, η μία μετά την άλλη"
    }
  },
  "vi": {
    "strings": {
      "s.mstodo.title": "Microsoft To Do (việc cần làm)",
      "s.mstodo.enable": "Kết nối Microsoft To Do (cho tiện ích Việc cần làm)",
      "s.mstodo.hint": "Tác nhân đọc các danh sách và việc chưa xong của bạn mỗi 2 phút, chỉ khi có tiện ích Việc cần làm trên một trang, và đánh dấu một việc là đã xong khi bạn chạm vào nó trên điện thoại. Hãy đăng ký một ứng dụng miễn phí của riêng bạn trong Microsoft Entra, dán ID ứng dụng (máy khách) vào đây, bấm Lưu rồi bấm Đăng nhập. Phiên đăng nhập ở lại trên máy tính này: không bao giờ tới điện thoại, trang này hay nhật ký. Từng bước: docs/MSTODO.md.",
      "s.mstodo.clientId": "ID ứng dụng (máy khách)",
      "s.mstodo.signIn": "Đăng nhập",
      "s.mstodo.signOut": "Đăng xuất",
      "s.mstodo.signedIn": "Đã đăng nhập.",
      "s.mstodo.signedOut": "Chưa đăng nhập.",
      "s.mstodo.code": "Mở {url} và nhập mã {code}",
      "s.mstodo.waiting": "Đang chờ bạn đăng nhập…",
      "w.mstodo.title": "Việc cần làm",
      "w.mstodo.turnOn": "Bật Microsoft To Do trong Cài đặt › Chung",
      "w.mstodo.signIn": "Đăng nhập Microsoft To Do trong Cài đặt › Chung",
      "w.mstodo.none": "Không có việc nào chưa xong",
      "w.mstodo.noLists": "Không có danh sách nào để hiện",
      "w.mstodo.failed": "Không thể thay đổi việc này"
    },
    "catalog": {
      "Microsoft To Do": "Microsoft To Do (việc cần làm)",
      "Your Microsoft To Do lists and their open tasks; tap a task to mark it completed (needs your own app registration and a sign-in, see docs/MSTODO.md).": "Các danh sách Microsoft To Do và việc chưa xong của bạn; chạm vào một việc để đánh dấu đã xong (cần đăng ký ứng dụng riêng và đăng nhập, xem docs/MSTODO.md).",
      "Lists to show, by name, separated by commas (empty = all)": "Danh sách cần hiện, theo tên, cách nhau bằng dấu phẩy (để trống = tất cả)",
      "Layout": "Bố cục",
      "One list at a time, with tabs": "Mỗi lần một danh sách, có thẻ",
      "Every list, one after another": "Mọi danh sách, lần lượt từng cái"
    }
  },
  "zh": {
    "strings": {
      "s.mstodo.title": "Microsoft To Do",
      "s.mstodo.enable": "连接 Microsoft To Do（用于待办事项小组件）",
      "s.mstodo.hint": "代理每 2 分钟读取一次你的列表及其未完成任务，仅在某个页面上有待办事项小组件时进行；你在手机上点按任务时，会将其标记为已完成。请在 Microsoft Entra 中注册一个你自己的免费应用，将其应用程序(客户端) ID 粘贴到这里，点击“保存”，然后点击“登录”。登录信息只留在这台电脑上：绝不会发送到手机、此页面或日志。分步说明：docs/MSTODO.md。",
      "s.mstodo.clientId": "应用程序(客户端) ID",
      "s.mstodo.signIn": "登录",
      "s.mstodo.signOut": "退出登录",
      "s.mstodo.signedIn": "已登录。",
      "s.mstodo.signedOut": "未登录。",
      "s.mstodo.code": "打开 {url} 并输入代码 {code}",
      "s.mstodo.waiting": "正在等待你登录…",
      "w.mstodo.title": "待办事项",
      "w.mstodo.turnOn": "在“设置 › 常规”中开启 Microsoft To Do",
      "w.mstodo.signIn": "在“设置 › 常规”中登录 Microsoft To Do",
      "w.mstodo.none": "没有未完成的任务",
      "w.mstodo.noLists": "没有可显示的列表",
      "w.mstodo.failed": "无法更改该任务"
    },
    "catalog": {
      "Microsoft To Do": "Microsoft To Do",
      "Your Microsoft To Do lists and their open tasks; tap a task to mark it completed (needs your own app registration and a sign-in, see docs/MSTODO.md).": "你的 Microsoft To Do 列表及其未完成任务；点按任务即可标记为已完成（需要你自己的应用注册并登录，见 docs/MSTODO.md）。",
      "Lists to show, by name, separated by commas (empty = all)": "要显示的列表，按名称，以逗号分隔（留空 = 全部）",
      "Layout": "布局",
      "One list at a time, with tabs": "一次一个列表，带标签页",
      "Every list, one after another": "所有列表，依次显示"
    }
  },
  "ja": {
    "strings": {
      "s.mstodo.title": "Microsoft To Do",
      "s.mstodo.enable": "Microsoft To Do に接続（To Do ウィジェット用）",
      "s.mstodo.hint": "エージェントは 2 分ごとにリストと未完了のタスクを読み取ります。ページに To Do ウィジェットがある間だけです。スマートフォンでタスクをタップすると完了にします。Microsoft Entra で自分専用の無料アプリを登録し、そのアプリケーション (クライアント) ID をここに貼り付けて「保存」をクリックし、「サインイン」をクリックしてください。サインイン情報はこのコンピューターに残り、スマートフォン、このページ、ログには送られません。手順: docs/MSTODO.md。",
      "s.mstodo.clientId": "アプリケーション (クライアント) ID",
      "s.mstodo.signIn": "サインイン",
      "s.mstodo.signOut": "サインアウト",
      "s.mstodo.signedIn": "サインイン済み。",
      "s.mstodo.signedOut": "サインインしていません。",
      "s.mstodo.code": "{url} を開いてコード {code} を入力してください",
      "s.mstodo.waiting": "サインインを待っています…",
      "w.mstodo.title": "To Do",
      "w.mstodo.turnOn": "設定 › 一般 で Microsoft To Do をオンにしてください",
      "w.mstodo.signIn": "設定 › 一般 で Microsoft To Do にサインインしてください",
      "w.mstodo.none": "未完了のタスクはありません",
      "w.mstodo.noLists": "表示するリストがありません",
      "w.mstodo.failed": "タスクを変更できませんでした"
    },
    "catalog": {
      "Microsoft To Do": "Microsoft To Do",
      "Your Microsoft To Do lists and their open tasks; tap a task to mark it completed (needs your own app registration and a sign-in, see docs/MSTODO.md).": "Microsoft To Do のリストと未完了のタスク。タスクをタップすると完了にします（自分のアプリ登録とサインインが必要。docs/MSTODO.md を参照）。",
      "Lists to show, by name, separated by commas (empty = all)": "表示するリスト（名前、カンマ区切り。空 = すべて）",
      "Layout": "レイアウト",
      "One list at a time, with tabs": "一度に 1 つのリスト（タブ付き）",
      "Every list, one after another": "すべてのリストを順に表示"
    }
  },
  "ko": {
    "strings": {
      "s.mstodo.title": "Microsoft To Do",
      "s.mstodo.enable": "Microsoft To Do 연결(To Do 위젯용)",
      "s.mstodo.hint": "에이전트는 페이지에 To Do 위젯이 있는 동안에만 2분마다 목록과 미완료 작업을 읽고, 휴대폰에서 작업을 탭하면 완료로 표시합니다. Microsoft Entra에서 나만의 무료 앱을 등록하고 애플리케이션(클라이언트) ID를 여기에 붙여 넣은 뒤 저장을 누르고 로그인을 누르세요. 로그인 정보는 이 컴퓨터에만 남으며 휴대폰, 이 페이지, 로그로는 절대 전달되지 않습니다. 단계별 안내: docs/MSTODO.md.",
      "s.mstodo.clientId": "애플리케이션(클라이언트) ID",
      "s.mstodo.signIn": "로그인",
      "s.mstodo.signOut": "로그아웃",
      "s.mstodo.signedIn": "로그인했습니다.",
      "s.mstodo.signedOut": "로그인하지 않았습니다.",
      "s.mstodo.code": "{url}을(를) 열고 코드 {code}을(를) 입력하세요",
      "s.mstodo.waiting": "로그인을 기다리는 중…",
      "w.mstodo.title": "할 일",
      "w.mstodo.turnOn": "설정 › 일반에서 Microsoft To Do를 켜세요",
      "w.mstodo.signIn": "설정 › 일반에서 Microsoft To Do에 로그인하세요",
      "w.mstodo.none": "미완료 작업 없음",
      "w.mstodo.noLists": "표시할 목록 없음",
      "w.mstodo.failed": "작업을 변경할 수 없습니다"
    },
    "catalog": {
      "Microsoft To Do": "Microsoft To Do",
      "Your Microsoft To Do lists and their open tasks; tap a task to mark it completed (needs your own app registration and a sign-in, see docs/MSTODO.md).": "Microsoft To Do 목록과 미완료 작업. 작업을 탭하면 완료로 표시합니다(나만의 앱 등록과 로그인 필요, docs/MSTODO.md 참조).",
      "Lists to show, by name, separated by commas (empty = all)": "표시할 목록, 이름으로, 쉼표로 구분(비우면 모두)",
      "Layout": "레이아웃",
      "One list at a time, with tabs": "한 번에 한 목록, 탭 포함",
      "Every list, one after another": "모든 목록을 차례로"
    }
  },
  "id": {
    "strings": {
      "s.mstodo.title": "Microsoft To Do",
      "s.mstodo.enable": "Hubungkan Microsoft To Do (untuk widget To Do)",
      "s.mstodo.hint": "Agen membaca daftar Anda dan tugas yang belum selesai setiap 2 menit, hanya selama ada widget To Do di sebuah halaman, dan menandai tugas sebagai selesai saat Anda mengetuknya di ponsel. Daftarkan aplikasi gratis milik Anda di Microsoft Entra, tempel ID aplikasi (klien) di sini, klik Simpan, lalu Masuk. Proses masuk tetap di komputer ini: tidak pernah sampai ke ponsel, halaman ini, atau log. Langkah demi langkah: docs/MSTODO.md.",
      "s.mstodo.clientId": "ID aplikasi (klien)",
      "s.mstodo.signIn": "Masuk",
      "s.mstodo.signOut": "Keluar",
      "s.mstodo.signedIn": "Sudah masuk.",
      "s.mstodo.signedOut": "Belum masuk.",
      "s.mstodo.code": "Buka {url} dan masukkan kode {code}",
      "s.mstodo.waiting": "Menunggu Anda masuk…",
      "w.mstodo.title": "Tugas",
      "w.mstodo.turnOn": "Aktifkan Microsoft To Do di Pengaturan › Umum",
      "w.mstodo.signIn": "Masuk ke Microsoft To Do di Pengaturan › Umum",
      "w.mstodo.none": "Tidak ada tugas yang belum selesai",
      "w.mstodo.noLists": "Tidak ada daftar untuk ditampilkan",
      "w.mstodo.failed": "Tidak dapat mengubah tugas"
    },
    "catalog": {
      "Microsoft To Do": "Microsoft To Do",
      "Your Microsoft To Do lists and their open tasks; tap a task to mark it completed (needs your own app registration and a sign-in, see docs/MSTODO.md).": "Daftar Microsoft To Do Anda dan tugas yang belum selesai; ketuk tugas untuk menandainya selesai (perlu pendaftaran aplikasi sendiri dan masuk, lihat docs/MSTODO.md).",
      "Lists to show, by name, separated by commas (empty = all)": "Daftar yang ditampilkan, menurut nama, dipisahkan koma (kosong = semua)",
      "Layout": "Tata letak",
      "One list at a time, with tabs": "Satu daftar sekaligus, dengan tab",
      "Every list, one after another": "Semua daftar, satu demi satu"
    }
  },
  "th": {
    "strings": {
      "s.mstodo.title": "Microsoft To Do",
      "s.mstodo.enable": "เชื่อมต่อ Microsoft To Do (สำหรับวิดเจ็ต To Do)",
      "s.mstodo.hint": "เอเจนต์จะอ่านรายการของคุณและงานที่ยังไม่เสร็จทุก 2 นาที เฉพาะเมื่อมีวิดเจ็ต To Do อยู่ในหน้าใดหน้าหนึ่ง และจะทำเครื่องหมายว่างานเสร็จแล้วเมื่อคุณแตะบนโทรศัพท์ ลงทะเบียนแอปฟรีของคุณเองใน Microsoft Entra วาง ID แอปพลิเคชัน (ไคลเอ็นต์) ที่นี่ คลิกบันทึก แล้วคลิกลงชื่อเข้าใช้ การลงชื่อเข้าใช้จะอยู่บนคอมพิวเตอร์เครื่องนี้เท่านั้น ไม่ถูกส่งไปยังโทรศัพท์ หน้านี้ หรือบันทึก ทีละขั้นตอน: docs/MSTODO.md",
      "s.mstodo.clientId": "ID แอปพลิเคชัน (ไคลเอ็นต์)",
      "s.mstodo.signIn": "ลงชื่อเข้าใช้",
      "s.mstodo.signOut": "ออกจากระบบ",
      "s.mstodo.signedIn": "ลงชื่อเข้าใช้แล้ว",
      "s.mstodo.signedOut": "ยังไม่ได้ลงชื่อเข้าใช้",
      "s.mstodo.code": "เปิด {url} แล้วป้อนรหัส {code}",
      "s.mstodo.waiting": "กำลังรอให้คุณลงชื่อเข้าใช้…",
      "w.mstodo.title": "สิ่งที่ต้องทำ",
      "w.mstodo.turnOn": "เปิด Microsoft To Do ในการตั้งค่า › ทั่วไป",
      "w.mstodo.signIn": "ลงชื่อเข้าใช้ Microsoft To Do ในการตั้งค่า › ทั่วไป",
      "w.mstodo.none": "ไม่มีงานที่ยังไม่เสร็จ",
      "w.mstodo.noLists": "ไม่มีรายการให้แสดง",
      "w.mstodo.failed": "ไม่สามารถเปลี่ยนงานได้"
    },
    "catalog": {
      "Microsoft To Do": "Microsoft To Do",
      "Your Microsoft To Do lists and their open tasks; tap a task to mark it completed (needs your own app registration and a sign-in, see docs/MSTODO.md).": "รายการ Microsoft To Do ของคุณและงานที่ยังไม่เสร็จ แตะงานเพื่อทำเครื่องหมายว่าเสร็จแล้ว (ต้องลงทะเบียนแอปของคุณเองและลงชื่อเข้าใช้ ดู docs/MSTODO.md)",
      "Lists to show, by name, separated by commas (empty = all)": "รายการที่จะแสดง ตามชื่อ คั่นด้วยจุลภาค (ว่าง = ทั้งหมด)",
      "Layout": "เค้าโครง",
      "One list at a time, with tabs": "ทีละรายการ พร้อมแท็บ",
      "Every list, one after another": "ทุกรายการ ต่อกันไป"
    }
  },
  "uk": {
    "strings": {
      "s.mstodo.title": "Microsoft To Do",
      "s.mstodo.enable": "Підключити Microsoft To Do (для віджета To Do)",
      "s.mstodo.hint": "Агент кожні 2 хвилини читає ваші списки та їхні відкриті завдання, лише поки віджет To Do є на сторінці, і позначає завдання виконаним, коли ви торкаєтеся його на телефоні. Зареєструйте власний безкоштовний застосунок у Microsoft Entra, вставте сюди його ідентифікатор застосунку (клієнта), натисніть «Зберегти», а потім «Увійти». Вхід залишається на цьому комп’ютері: він ніколи не потрапляє на телефон, на цю сторінку чи до журналу. Покроково: docs/MSTODO.md.",
      "s.mstodo.clientId": "Ідентифікатор застосунку (клієнта)",
      "s.mstodo.signIn": "Увійти",
      "s.mstodo.signOut": "Вийти",
      "s.mstodo.signedIn": "Вхід виконано.",
      "s.mstodo.signedOut": "Вхід не виконано.",
      "s.mstodo.code": "Відкрийте {url} і введіть код {code}",
      "s.mstodo.waiting": "Очікування входу…",
      "w.mstodo.title": "Завдання",
      "w.mstodo.turnOn": "Увімкніть Microsoft To Do в Налаштування › Загальні",
      "w.mstodo.signIn": "Увійдіть у Microsoft To Do в Налаштування › Загальні",
      "w.mstodo.none": "Немає відкритих завдань",
      "w.mstodo.noLists": "Немає списків для показу",
      "w.mstodo.failed": "Не вдалося змінити завдання"
    },
    "catalog": {
      "Microsoft To Do": "Microsoft To Do",
      "Your Microsoft To Do lists and their open tasks; tap a task to mark it completed (needs your own app registration and a sign-in, see docs/MSTODO.md).": "Ваші списки Microsoft To Do та їхні відкриті завдання; торкніться завдання, щоб позначити його виконаним (потрібні власна реєстрація застосунку та вхід, див. docs/MSTODO.md).",
      "Lists to show, by name, separated by commas (empty = all)": "Списки для показу, за назвою, через кому (порожньо = усі)",
      "Layout": "Макет",
      "One list at a time, with tabs": "По одному списку, з вкладками",
      "Every list, one after another": "Усі списки, один за одним"
    }
  },
  "hi": {
    "strings": {
      "s.mstodo.title": "Microsoft To Do",
      "s.mstodo.enable": "Microsoft To Do कनेक्ट करें (To Do विजेट के लिए)",
      "s.mstodo.hint": "एजेंट हर 2 मिनट में आपकी सूचियाँ और उनके खुले कार्य पढ़ता है, केवल तब जब किसी पेज पर To Do विजेट हो, और फ़ोन पर किसी कार्य को टैप करने पर उसे पूरा चिह्नित करता है। Microsoft Entra में अपना एक मुफ़्त ऐप रजिस्टर करें, उसका एप्लिकेशन (क्लाइंट) ID यहाँ चिपकाएँ, सहेजें पर क्लिक करें, फिर साइन इन करें। साइन-इन इसी कंप्यूटर पर रहता है: यह कभी फ़ोन, इस पेज या लॉग तक नहीं पहुँचता। चरण दर चरण: docs/MSTODO.md.",
      "s.mstodo.clientId": "एप्लिकेशन (क्लाइंट) ID",
      "s.mstodo.signIn": "साइन इन करें",
      "s.mstodo.signOut": "साइन आउट करें",
      "s.mstodo.signedIn": "साइन इन हो गया।",
      "s.mstodo.signedOut": "साइन इन नहीं है।",
      "s.mstodo.code": "{url} खोलें और कोड {code} दर्ज करें",
      "s.mstodo.waiting": "आपके साइन इन करने की प्रतीक्षा हो रही है…",
      "w.mstodo.title": "कार्य",
      "w.mstodo.turnOn": "सेटिंग्स › सामान्य में Microsoft To Do चालू करें",
      "w.mstodo.signIn": "सेटिंग्स › सामान्य में Microsoft To Do में साइन इन करें",
      "w.mstodo.none": "कोई खुला कार्य नहीं",
      "w.mstodo.noLists": "दिखाने के लिए कोई सूची नहीं",
      "w.mstodo.failed": "कार्य बदला नहीं जा सका"
    },
    "catalog": {
      "Microsoft To Do": "Microsoft To Do",
      "Your Microsoft To Do lists and their open tasks; tap a task to mark it completed (needs your own app registration and a sign-in, see docs/MSTODO.md).": "आपकी Microsoft To Do सूचियाँ और उनके खुले कार्य; किसी कार्य को पूरा चिह्नित करने के लिए उसे टैप करें (अपना ऐप रजिस्ट्रेशन और साइन-इन चाहिए, देखें docs/MSTODO.md)।",
      "Lists to show, by name, separated by commas (empty = all)": "दिखाने वाली सूचियाँ, नाम से, अल्पविराम से अलग (खाली = सभी)",
      "Layout": "लेआउट",
      "One list at a time, with tabs": "एक बार में एक सूची, टैब के साथ",
      "Every list, one after another": "सभी सूचियाँ, एक के बाद एक"
    }
  },
  "cs": {
    "strings": {
      "s.mstodo.title": "Microsoft To Do",
      "s.mstodo.enable": "Připojit Microsoft To Do (pro widget To Do)",
      "s.mstodo.hint": "Agent každé 2 minuty čte vaše seznamy a jejich otevřené úkoly, jen dokud je widget To Do na některé stránce, a označí úkol jako dokončený, když na něj klepnete v telefonu. Zaregistrujte si vlastní bezplatnou aplikaci v Microsoft Entra, vložte sem její ID aplikace (klienta), klikněte na Uložit a pak na Přihlásit se. Přihlášení zůstává na tomto počítači: nikdy se nedostane do telefonu, na tuto stránku ani do protokolu. Krok za krokem: docs/MSTODO.md.",
      "s.mstodo.clientId": "ID aplikace (klienta)",
      "s.mstodo.signIn": "Přihlásit se",
      "s.mstodo.signOut": "Odhlásit se",
      "s.mstodo.signedIn": "Přihlášeno.",
      "s.mstodo.signedOut": "Nepřihlášeno.",
      "s.mstodo.code": "Otevřete {url} a zadejte kód {code}",
      "s.mstodo.waiting": "Čeká se na vaše přihlášení…",
      "w.mstodo.title": "Úkoly",
      "w.mstodo.turnOn": "Zapněte Microsoft To Do v Nastavení › Obecné",
      "w.mstodo.signIn": "Přihlaste se k Microsoft To Do v Nastavení › Obecné",
      "w.mstodo.none": "Žádné otevřené úkoly",
      "w.mstodo.noLists": "Žádné seznamy k zobrazení",
      "w.mstodo.failed": "Úkol se nepodařilo změnit"
    },
    "catalog": {
      "Microsoft To Do": "Microsoft To Do",
      "Your Microsoft To Do lists and their open tasks; tap a task to mark it completed (needs your own app registration and a sign-in, see docs/MSTODO.md).": "Vaše seznamy Microsoft To Do a jejich otevřené úkoly; klepnutím na úkol jej označíte jako dokončený (vyžaduje vlastní registraci aplikace a přihlášení, viz docs/MSTODO.md).",
      "Lists to show, by name, separated by commas (empty = all)": "Seznamy k zobrazení, podle názvu, oddělené čárkami (prázdné = všechny)",
      "Layout": "Rozvržení",
      "One list at a time, with tabs": "Jeden seznam najednou, s kartami",
      "Every list, one after another": "Všechny seznamy, jeden za druhým"
    }
  },
  "ar": {
    "strings": {
      "s.mstodo.title": "Microsoft To Do",
      "s.mstodo.enable": "ربط Microsoft To Do (لأداة To Do)",
      "s.mstodo.hint": "يقرأ الوكيل قوائمك ومهامها المفتوحة كل دقيقتين، فقط ما دامت أداة To Do موجودة في صفحة، ويضع علامة اكتمال على المهمة عندما تلمسها في الهاتف. سجّل تطبيقًا مجانيًا خاصًا بك في Microsoft Entra، والصق هنا معرّف التطبيق (العميل)، ثم انقر حفظ ثم تسجيل الدخول. يبقى تسجيل الدخول على هذا الكمبيوتر: لا يصل أبدًا إلى الهاتف أو هذه الصفحة أو السجل. خطوة بخطوة: docs/MSTODO.md.",
      "s.mstodo.clientId": "معرّف التطبيق (العميل)",
      "s.mstodo.signIn": "تسجيل الدخول",
      "s.mstodo.signOut": "تسجيل الخروج",
      "s.mstodo.signedIn": "تم تسجيل الدخول.",
      "s.mstodo.signedOut": "لم يتم تسجيل الدخول.",
      "s.mstodo.code": "افتح {url} وأدخل الرمز {code}",
      "s.mstodo.waiting": "في انتظار تسجيل دخولك…",
      "w.mstodo.title": "المهام",
      "w.mstodo.turnOn": "شغّل Microsoft To Do من الإعدادات › عام",
      "w.mstodo.signIn": "سجّل الدخول إلى Microsoft To Do من الإعدادات › عام",
      "w.mstodo.none": "لا توجد مهام مفتوحة",
      "w.mstodo.noLists": "لا توجد قوائم لعرضها",
      "w.mstodo.failed": "تعذّر تغيير المهمة"
    },
    "catalog": {
      "Microsoft To Do": "Microsoft To Do",
      "Your Microsoft To Do lists and their open tasks; tap a task to mark it completed (needs your own app registration and a sign-in, see docs/MSTODO.md).": "قوائمك في Microsoft To Do ومهامها المفتوحة؛ المس مهمة لتضع عليها علامة اكتمال (يتطلب تسجيل تطبيق خاص بك وتسجيل الدخول، راجع docs/MSTODO.md).",
      "Lists to show, by name, separated by commas (empty = all)": "القوائم المعروضة، بالاسم، مفصولة بفواصل (فارغ = الكل)",
      "Layout": "التخطيط",
      "One list at a time, with tabs": "قائمة واحدة في كل مرة، مع علامات تبويب",
      "Every list, one after another": "كل القوائم، واحدة تلو الأخرى"
    }
  },
  "zh-Hant": {
    "strings": {
      "s.mstodo.title": "Microsoft To Do",
      "s.mstodo.enable": "連接 Microsoft To Do（用於待辦事項小工具）",
      "s.mstodo.hint": "代理程式每 2 分鐘讀取一次你的清單及其未完成工作，僅在某個頁面上有待辦事項小工具時進行；你在手機上點按工作時，會將其標示為已完成。請在 Microsoft Entra 中註冊一個你自己的免費應用程式，將其應用程式(用戶端) 識別碼貼到這裡，按一下「儲存」，然後按一下「登入」。登入資訊只留在這台電腦上：絕不會傳送到手機、此頁面或記錄檔。逐步說明：docs/MSTODO.md。",
      "s.mstodo.clientId": "應用程式(用戶端) 識別碼",
      "s.mstodo.signIn": "登入",
      "s.mstodo.signOut": "登出",
      "s.mstodo.signedIn": "已登入。",
      "s.mstodo.signedOut": "未登入。",
      "s.mstodo.code": "開啟 {url} 並輸入代碼 {code}",
      "s.mstodo.waiting": "正在等待你登入…",
      "w.mstodo.title": "待辦事項",
      "w.mstodo.turnOn": "在「設定 › 一般」中開啟 Microsoft To Do",
      "w.mstodo.signIn": "在「設定 › 一般」中登入 Microsoft To Do",
      "w.mstodo.none": "沒有未完成的工作",
      "w.mstodo.noLists": "沒有可顯示的清單",
      "w.mstodo.failed": "無法變更該工作"
    },
    "catalog": {
      "Microsoft To Do": "Microsoft To Do",
      "Your Microsoft To Do lists and their open tasks; tap a task to mark it completed (needs your own app registration and a sign-in, see docs/MSTODO.md).": "你的 Microsoft To Do 清單及其未完成工作；點按工作即可標示為已完成（需要你自己的應用程式註冊並登入，見 docs/MSTODO.md）。",
      "Lists to show, by name, separated by commas (empty = all)": "要顯示的清單，依名稱，以逗號分隔（留空 = 全部）",
      "Layout": "版面配置",
      "One list at a time, with tabs": "一次一個清單，附索引標籤",
      "Every list, one after another": "所有清單，依序顯示"
    }
  },
  "fa": {
    "strings": {
      "s.mstodo.title": "Microsoft To Do",
      "s.mstodo.enable": "اتصال Microsoft To Do (برای ابزارک To Do)",
      "s.mstodo.hint": "عامل هر ۲ دقیقه، فقط تا وقتی ابزارک To Do روی یک صفحه است، فهرست‌ها و کارهای باز شما را می‌خواند و وقتی روی تلفن به کاری ضربه بزنید آن را انجام‌شده علامت می‌زند. یک برنامهٔ رایگان از آن خودتان در Microsoft Entra ثبت کنید، شناسهٔ برنامه (کلاینت) آن را اینجا بچسبانید، روی ذخیره و سپس ورود کلیک کنید. ورود روی همین رایانه می‌ماند: هرگز به تلفن، این صفحه یا گزارش نمی‌رسد. گام‌به‌گام: docs/MSTODO.md.",
      "s.mstodo.clientId": "شناسهٔ برنامه (کلاینت)",
      "s.mstodo.signIn": "ورود",
      "s.mstodo.signOut": "خروج",
      "s.mstodo.signedIn": "وارد شده‌اید.",
      "s.mstodo.signedOut": "وارد نشده‌اید.",
      "s.mstodo.code": "{url} را باز کنید و کد {code} را وارد کنید",
      "s.mstodo.waiting": "در انتظار ورود شما…",
      "w.mstodo.title": "کارها",
      "w.mstodo.turnOn": "Microsoft To Do را در تنظیمات › عمومی روشن کنید",
      "w.mstodo.signIn": "در تنظیمات › عمومی وارد Microsoft To Do شوید",
      "w.mstodo.none": "کار بازی نیست",
      "w.mstodo.noLists": "فهرستی برای نمایش نیست",
      "w.mstodo.failed": "تغییر کار ممکن نشد"
    },
    "catalog": {
      "Microsoft To Do": "Microsoft To Do",
      "Your Microsoft To Do lists and their open tasks; tap a task to mark it completed (needs your own app registration and a sign-in, see docs/MSTODO.md).": "فهرست‌های Microsoft To Do شما و کارهای باز آن‌ها؛ برای انجام‌شده علامت زدن یک کار روی آن ضربه بزنید (به ثبت برنامهٔ خودتان و ورود نیاز دارد، docs/MSTODO.md را ببینید).",
      "Lists to show, by name, separated by commas (empty = all)": "فهرست‌های نمایش‌داده‌شده، با نام، جداشده با ویرگول (خالی = همه)",
      "Layout": "چیدمان",
      "One list at a time, with tabs": "هر بار یک فهرست، با زبانه‌ها",
      "Every list, one after another": "همهٔ فهرست‌ها، یکی پس از دیگری"
    }
  }
}));
