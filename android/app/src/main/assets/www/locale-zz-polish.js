'use strict';
// RevBox interface translations for the Open windows widget, the calendar widgets' Join button and other RevBox
// additions. See docs/DEVELOPMENT.md for the locale checks.
// Loads after locale-zz-night.js and uses its deep merge (check-release.py parses the literal below).
window.RevBoxLocaleData = Object.assign(pbNightMerge(window.RevBoxLocaleData || {}, {
  "en": {
    "strings": {
      "w.windows.title": "Open windows",
      "w.windows.none": "No open windows",
      "w.windows.windowsOnly": "Only on Windows computers",
      "w.windows.turnOnControl": "Turn on \"Allow switching and closing windows\" in this widget's settings",
      "w.windows.failed": "Could not change the window",
      "w.windows.minimize": "Minimize",
      "w.windows.maximize": "Maximize",
      "w.windows.close": "Close",
      "w.calendar.join": "Join",
      "w.calendar.joining": "Opening the meeting on the computer…",
      "w.calendar.joinFailed": "Could not open the meeting"
    }
  },
  "tr": {
    "strings": {
      "w.windows.title": "Açık pencereler",
      "w.windows.none": "Açık pencere yok",
      "w.windows.windowsOnly": "Yalnızca Windows bilgisayarlarda",
      "w.windows.turnOnControl": "Bu widget'ın ayarlarında \"Pencereleri değiştirmeye ve kapatmaya izin ver\"i açın",
      "w.windows.failed": "Pencere değiştirilemedi",
      "w.windows.minimize": "Simge durumuna küçült",
      "w.windows.maximize": "Ekranı kapla",
      "w.windows.close": "Kapat",
      "w.calendar.join": "Katıl",
      "w.calendar.joining": "Toplantı bilgisayarda açılıyor…",
      "w.calendar.joinFailed": "Toplantı açılamadı"
    },
    "catalog": {
      "Open windows": "Açık pencereler",
      "The windows open on the computer, like Alt+Tab: tap one to bring it to the front, or minimize, maximize or close it (Windows).": "Bilgisayarda açık pencereler, Alt+Tab gibi: öne getirmek için birine dokunun ya da simge durumuna küçültün, ekranı kaplatın veya kapatın (Windows).",
      "Allow switching and closing windows from the phone": "Telefondan pencereleri değiştirmeye ve kapatmaya izin ver",
      "Show the window titles (off = only the app names)": "Pencere başlıklarını göster (kapalı = yalnızca uygulama adları)",
      "Join button for online meetings (Teams, Meet, Zoom; opens on the computer)": "Çevrimiçi toplantılar için Katıl düğmesi (Teams, Meet, Zoom; bilgisayarda açılır)"
    }
  },
  "de": {
    "strings": {
      "w.windows.title": "Offene Fenster",
      "w.windows.none": "Keine offenen Fenster",
      "w.windows.windowsOnly": "Nur auf Windows-Computern",
      "w.windows.turnOnControl": "Schalte „Fenster wechseln und schließen erlauben“ in den Einstellungen dieses Widgets ein",
      "w.windows.failed": "Das Fenster konnte nicht geändert werden",
      "w.windows.minimize": "Minimieren",
      "w.windows.maximize": "Maximieren",
      "w.windows.close": "Schließen",
      "w.calendar.join": "Beitreten",
      "w.calendar.joining": "Die Besprechung wird auf dem Computer geöffnet…",
      "w.calendar.joinFailed": "Die Besprechung konnte nicht geöffnet werden"
    },
    "catalog": {
      "Open windows": "Offene Fenster",
      "The windows open on the computer, like Alt+Tab: tap one to bring it to the front, or minimize, maximize or close it (Windows).": "Die offenen Fenster des Computers, wie Alt+Tab: Tippe auf eines, um es nach vorne zu holen, oder minimiere, maximiere oder schließe es (Windows).",
      "Allow switching and closing windows from the phone": "Fenster vom Telefon aus wechseln und schließen erlauben",
      "Show the window titles (off = only the app names)": "Fenstertitel anzeigen (aus = nur die App-Namen)",
      "Join button for online meetings (Teams, Meet, Zoom; opens on the computer)": "Beitreten-Knopf für Online-Besprechungen (Teams, Meet, Zoom; öffnet sich auf dem Computer)"
    }
  },
  "fr": {
    "strings": {
      "w.windows.title": "Fenêtres ouvertes",
      "w.windows.none": "Aucune fenêtre ouverte",
      "w.windows.windowsOnly": "Uniquement sur les ordinateurs Windows",
      "w.windows.turnOnControl": "Activez « Autoriser à changer et fermer les fenêtres » dans les réglages de ce widget",
      "w.windows.failed": "Impossible de modifier la fenêtre",
      "w.windows.minimize": "Réduire",
      "w.windows.maximize": "Agrandir",
      "w.windows.close": "Fermer",
      "w.calendar.join": "Rejoindre",
      "w.calendar.joining": "Ouverture de la réunion sur l’ordinateur…",
      "w.calendar.joinFailed": "Impossible d’ouvrir la réunion"
    },
    "catalog": {
      "Open windows": "Fenêtres ouvertes",
      "The windows open on the computer, like Alt+Tab: tap one to bring it to the front, or minimize, maximize or close it (Windows).": "Les fenêtres ouvertes sur l’ordinateur, comme Alt+Tab : touchez-en une pour la mettre au premier plan, ou réduisez-la, agrandissez-la ou fermez-la (Windows).",
      "Allow switching and closing windows from the phone": "Autoriser à changer et fermer les fenêtres depuis le téléphone",
      "Show the window titles (off = only the app names)": "Afficher les titres des fenêtres (désactivé = seulement le nom des apps)",
      "Join button for online meetings (Teams, Meet, Zoom; opens on the computer)": "Bouton Rejoindre pour les réunions en ligne (Teams, Meet, Zoom ; s’ouvre sur l’ordinateur)"
    }
  },
  "es": {
    "strings": {
      "w.windows.title": "Ventanas abiertas",
      "w.windows.none": "No hay ventanas abiertas",
      "w.windows.windowsOnly": "Solo en ordenadores con Windows",
      "w.windows.turnOnControl": "Activa «Permitir cambiar y cerrar ventanas» en los ajustes de este widget",
      "w.windows.failed": "No se pudo cambiar la ventana",
      "w.windows.minimize": "Minimizar",
      "w.windows.maximize": "Maximizar",
      "w.windows.close": "Cerrar",
      "w.calendar.join": "Unirse",
      "w.calendar.joining": "Abriendo la reunión en el ordenador…",
      "w.calendar.joinFailed": "No se pudo abrir la reunión"
    },
    "catalog": {
      "Open windows": "Ventanas abiertas",
      "The windows open on the computer, like Alt+Tab: tap one to bring it to the front, or minimize, maximize or close it (Windows).": "Las ventanas abiertas en el ordenador, como Alt+Tab: toca una para traerla al frente, o minimízala, maximízala o ciérrala (Windows).",
      "Allow switching and closing windows from the phone": "Permitir cambiar y cerrar ventanas desde el teléfono",
      "Show the window titles (off = only the app names)": "Mostrar los títulos de las ventanas (desactivado = solo el nombre de la app)",
      "Join button for online meetings (Teams, Meet, Zoom; opens on the computer)": "Botón Unirse para reuniones en línea (Teams, Meet, Zoom; se abre en el ordenador)"
    }
  },
  "it": {
    "strings": {
      "w.windows.title": "Finestre aperte",
      "w.windows.none": "Nessuna finestra aperta",
      "w.windows.windowsOnly": "Solo sui computer Windows",
      "w.windows.turnOnControl": "Attiva «Consenti di cambiare e chiudere le finestre» nelle impostazioni di questo widget",
      "w.windows.failed": "Impossibile modificare la finestra",
      "w.windows.minimize": "Riduci a icona",
      "w.windows.maximize": "Ingrandisci",
      "w.windows.close": "Chiudi",
      "w.calendar.join": "Partecipa",
      "w.calendar.joining": "Apertura della riunione sul computer…",
      "w.calendar.joinFailed": "Impossibile aprire la riunione"
    },
    "catalog": {
      "Open windows": "Finestre aperte",
      "The windows open on the computer, like Alt+Tab: tap one to bring it to the front, or minimize, maximize or close it (Windows).": "Le finestre aperte sul computer, come Alt+Tab: tocca una finestra per portarla in primo piano, o riducila a icona, ingrandiscila o chiudila (Windows).",
      "Allow switching and closing windows from the phone": "Consenti di cambiare e chiudere le finestre dal telefono",
      "Show the window titles (off = only the app names)": "Mostra i titoli delle finestre (disattivato = solo i nomi delle app)",
      "Join button for online meetings (Teams, Meet, Zoom; opens on the computer)": "Pulsante Partecipa per le riunioni online (Teams, Meet, Zoom; si apre sul computer)"
    }
  },
  "pt": {
    "strings": {
      "w.windows.title": "Janelas abertas",
      "w.windows.none": "Nenhuma janela aberta",
      "w.windows.windowsOnly": "Só em computadores Windows",
      "w.windows.turnOnControl": "Ative «Permitir mudar e fechar janelas» nas definições deste widget",
      "w.windows.failed": "Não foi possível alterar a janela",
      "w.windows.minimize": "Minimizar",
      "w.windows.maximize": "Maximizar",
      "w.windows.close": "Fechar",
      "w.calendar.join": "Participar",
      "w.calendar.joining": "A abrir a reunião no computador…",
      "w.calendar.joinFailed": "Não foi possível abrir a reunião"
    },
    "catalog": {
      "Open windows": "Janelas abertas",
      "The windows open on the computer, like Alt+Tab: tap one to bring it to the front, or minimize, maximize or close it (Windows).": "As janelas abertas no computador, como o Alt+Tab: toque numa para a trazer para a frente, ou minimize-a, maximize-a ou feche-a (Windows).",
      "Allow switching and closing windows from the phone": "Permitir mudar e fechar janelas a partir do telemóvel",
      "Show the window titles (off = only the app names)": "Mostrar os títulos das janelas (desligado = só os nomes das apps)",
      "Join button for online meetings (Teams, Meet, Zoom; opens on the computer)": "Botão Participar para reuniões online (Teams, Meet, Zoom; abre no computador)"
    }
  },
  "pt-BR": {
    "strings": {
      "w.windows.title": "Janelas abertas",
      "w.windows.none": "Nenhuma janela aberta",
      "w.windows.windowsOnly": "Só em computadores Windows",
      "w.windows.turnOnControl": "Ative \"Permitir trocar e fechar janelas\" nas configurações deste widget",
      "w.windows.failed": "Não foi possível alterar a janela",
      "w.windows.minimize": "Minimizar",
      "w.windows.maximize": "Maximizar",
      "w.windows.close": "Fechar",
      "w.calendar.join": "Participar",
      "w.calendar.joining": "Abrindo a reunião no computador…",
      "w.calendar.joinFailed": "Não foi possível abrir a reunião"
    },
    "catalog": {
      "Open windows": "Janelas abertas",
      "The windows open on the computer, like Alt+Tab: tap one to bring it to the front, or minimize, maximize or close it (Windows).": "As janelas abertas no computador, como o Alt+Tab: toque em uma para trazê-la para a frente, ou minimize, maximize ou feche (Windows).",
      "Allow switching and closing windows from the phone": "Permitir trocar e fechar janelas pelo celular",
      "Show the window titles (off = only the app names)": "Mostrar os títulos das janelas (desligado = só os nomes dos apps)",
      "Join button for online meetings (Teams, Meet, Zoom; opens on the computer)": "Botão Participar para reuniões online (Teams, Meet, Zoom; abre no computador)"
    }
  },
  "ro": {
    "strings": {
      "w.windows.title": "Ferestre deschise",
      "w.windows.none": "Nicio fereastră deschisă",
      "w.windows.windowsOnly": "Doar pe calculatoare cu Windows",
      "w.windows.turnOnControl": "Activează „Permite comutarea și închiderea ferestrelor” în setările acestui widget",
      "w.windows.failed": "Fereastra nu a putut fi schimbată",
      "w.windows.minimize": "Minimizează",
      "w.windows.maximize": "Maximizează",
      "w.windows.close": "Închide",
      "w.calendar.join": "Alătură-te",
      "w.calendar.joining": "Se deschide întâlnirea pe calculator…",
      "w.calendar.joinFailed": "Întâlnirea nu a putut fi deschisă"
    },
    "catalog": {
      "Open windows": "Ferestre deschise",
      "The windows open on the computer, like Alt+Tab: tap one to bring it to the front, or minimize, maximize or close it (Windows).": "Ferestrele deschise pe calculator, ca Alt+Tab: atinge una ca s-o aduci în față, sau minimizeaz-o, maximizeaz-o ori închide-o (Windows).",
      "Allow switching and closing windows from the phone": "Permite comutarea și închiderea ferestrelor de pe telefon",
      "Show the window titles (off = only the app names)": "Afișează titlurile ferestrelor (dezactivat = doar numele aplicațiilor)",
      "Join button for online meetings (Teams, Meet, Zoom; opens on the computer)": "Buton Alătură-te pentru întâlniri online (Teams, Meet, Zoom; se deschide pe calculator)"
    }
  },
  "nl": {
    "strings": {
      "w.windows.title": "Open vensters",
      "w.windows.none": "Geen open vensters",
      "w.windows.windowsOnly": "Alleen op Windows-computers",
      "w.windows.turnOnControl": "Zet \"Wisselen en sluiten van vensters toestaan\" aan in de instellingen van deze widget",
      "w.windows.failed": "Het venster kon niet worden gewijzigd",
      "w.windows.minimize": "Minimaliseren",
      "w.windows.maximize": "Maximaliseren",
      "w.windows.close": "Sluiten",
      "w.calendar.join": "Deelnemen",
      "w.calendar.joining": "De vergadering wordt op de computer geopend…",
      "w.calendar.joinFailed": "De vergadering kon niet worden geopend"
    },
    "catalog": {
      "Open windows": "Open vensters",
      "The windows open on the computer, like Alt+Tab: tap one to bring it to the front, or minimize, maximize or close it (Windows).": "De open vensters op de computer, zoals Alt+Tab: tik op een venster om het naar voren te halen, of minimaliseer, maximaliseer of sluit het (Windows).",
      "Allow switching and closing windows from the phone": "Wisselen en sluiten van vensters vanaf de telefoon toestaan",
      "Show the window titles (off = only the app names)": "Venstertitels tonen (uit = alleen de app-namen)",
      "Join button for online meetings (Teams, Meet, Zoom; opens on the computer)": "Deelnemen-knop voor onlinevergaderingen (Teams, Meet, Zoom; opent op de computer)"
    }
  },
  "pl": {
    "strings": {
      "w.windows.title": "Otwarte okna",
      "w.windows.none": "Brak otwartych okien",
      "w.windows.windowsOnly": "Tylko na komputerach z Windows",
      "w.windows.turnOnControl": "Włącz „Zezwalaj na przełączanie i zamykanie okien” w ustawieniach tego widżetu",
      "w.windows.failed": "Nie udało się zmienić okna",
      "w.windows.minimize": "Minimalizuj",
      "w.windows.maximize": "Maksymalizuj",
      "w.windows.close": "Zamknij",
      "w.calendar.join": "Dołącz",
      "w.calendar.joining": "Otwieranie spotkania na komputerze…",
      "w.calendar.joinFailed": "Nie udało się otworzyć spotkania"
    },
    "catalog": {
      "Open windows": "Otwarte okna",
      "The windows open on the computer, like Alt+Tab: tap one to bring it to the front, or minimize, maximize or close it (Windows).": "Okna otwarte na komputerze, jak Alt+Tab: dotknij okna, aby je wysunąć na wierzch, albo je zminimalizuj, zmaksymalizuj lub zamknij (Windows).",
      "Allow switching and closing windows from the phone": "Zezwalaj na przełączanie i zamykanie okien z telefonu",
      "Show the window titles (off = only the app names)": "Pokazuj tytuły okien (wyłączone = tylko nazwy aplikacji)",
      "Join button for online meetings (Teams, Meet, Zoom; opens on the computer)": "Przycisk Dołącz dla spotkań online (Teams, Meet, Zoom; otwiera się na komputerze)"
    }
  },
  "ru": {
    "strings": {
      "w.windows.title": "Открытые окна",
      "w.windows.none": "Нет открытых окон",
      "w.windows.windowsOnly": "Только на компьютерах с Windows",
      "w.windows.turnOnControl": "Включите «Разрешить переключать и закрывать окна» в настройках этого виджета",
      "w.windows.failed": "Не удалось изменить окно",
      "w.windows.minimize": "Свернуть",
      "w.windows.maximize": "Развернуть",
      "w.windows.close": "Закрыть",
      "w.calendar.join": "Подключиться",
      "w.calendar.joining": "Встреча открывается на компьютере…",
      "w.calendar.joinFailed": "Не удалось открыть встречу"
    },
    "catalog": {
      "Open windows": "Открытые окна",
      "The windows open on the computer, like Alt+Tab: tap one to bring it to the front, or minimize, maximize or close it (Windows).": "Окна, открытые на компьютере, как Alt+Tab: коснитесь окна, чтобы вывести его на передний план, или сверните, разверните либо закройте его (Windows).",
      "Allow switching and closing windows from the phone": "Разрешить переключать и закрывать окна с телефона",
      "Show the window titles (off = only the app names)": "Показывать заголовки окон (выкл. = только названия приложений)",
      "Join button for online meetings (Teams, Meet, Zoom; opens on the computer)": "Кнопка «Подключиться» для онлайн-встреч (Teams, Meet, Zoom; открывается на компьютере)"
    }
  },
  "el": {
    "strings": {
      "w.windows.title": "Ανοιχτά παράθυρα",
      "w.windows.none": "Κανένα ανοιχτό παράθυρο",
      "w.windows.windowsOnly": "Μόνο σε υπολογιστές Windows",
      "w.windows.turnOnControl": "Ενεργοποιήστε το «Να επιτρέπεται η εναλλαγή και το κλείσιμο παραθύρων» στις ρυθμίσεις αυτού του widget",
      "w.windows.failed": "Δεν ήταν δυνατή η αλλαγή του παραθύρου",
      "w.windows.minimize": "Ελαχιστοποίηση",
      "w.windows.maximize": "Μεγιστοποίηση",
      "w.windows.close": "Κλείσιμο",
      "w.calendar.join": "Συμμετοχή",
      "w.calendar.joining": "Η σύσκεψη ανοίγει στον υπολογιστή…",
      "w.calendar.joinFailed": "Δεν ήταν δυνατό το άνοιγμα της σύσκεψης"
    },
    "catalog": {
      "Open windows": "Ανοιχτά παράθυρα",
      "The windows open on the computer, like Alt+Tab: tap one to bring it to the front, or minimize, maximize or close it (Windows).": "Τα ανοιχτά παράθυρα του υπολογιστή, όπως το Alt+Tab: πατήστε ένα για να έρθει μπροστά ή ελαχιστοποιήστε, μεγιστοποιήστε ή κλείστε το (Windows).",
      "Allow switching and closing windows from the phone": "Να επιτρέπεται η εναλλαγή και το κλείσιμο παραθύρων από το τηλέφωνο",
      "Show the window titles (off = only the app names)": "Εμφάνιση των τίτλων των παραθύρων (απενεργοποιημένο = μόνο τα ονόματα των εφαρμογών)",
      "Join button for online meetings (Teams, Meet, Zoom; opens on the computer)": "Κουμπί Συμμετοχή για διαδικτυακές συσκέψεις (Teams, Meet, Zoom· ανοίγει στον υπολογιστή)"
    }
  },
  "vi": {
    "strings": {
      "w.windows.title": "Cửa sổ đang mở",
      "w.windows.none": "Không có cửa sổ nào đang mở",
      "w.windows.windowsOnly": "Chỉ trên máy tính Windows",
      "w.windows.turnOnControl": "Bật \"Cho phép chuyển và đóng cửa sổ\" trong cài đặt của tiện ích này",
      "w.windows.failed": "Không thể thay đổi cửa sổ",
      "w.windows.minimize": "Thu nhỏ",
      "w.windows.maximize": "Phóng to",
      "w.windows.close": "Đóng",
      "w.calendar.join": "Tham gia",
      "w.calendar.joining": "Đang mở cuộc họp trên máy tính…",
      "w.calendar.joinFailed": "Không thể mở cuộc họp"
    },
    "catalog": {
      "Open windows": "Cửa sổ đang mở",
      "The windows open on the computer, like Alt+Tab: tap one to bring it to the front, or minimize, maximize or close it (Windows).": "Các cửa sổ đang mở trên máy tính, như Alt+Tab: chạm vào một cửa sổ để đưa lên trước, hoặc thu nhỏ, phóng to hay đóng nó (Windows).",
      "Allow switching and closing windows from the phone": "Cho phép chuyển và đóng cửa sổ từ điện thoại",
      "Show the window titles (off = only the app names)": "Hiện tiêu đề cửa sổ (tắt = chỉ tên ứng dụng)",
      "Join button for online meetings (Teams, Meet, Zoom; opens on the computer)": "Nút Tham gia cho cuộc họp trực tuyến (Teams, Meet, Zoom; mở trên máy tính)"
    }
  },
  "zh": {
    "strings": {
      "w.windows.title": "打开的窗口",
      "w.windows.none": "没有打开的窗口",
      "w.windows.windowsOnly": "仅限 Windows 电脑",
      "w.windows.turnOnControl": "请在此小组件的设置中打开“允许切换和关闭窗口”",
      "w.windows.failed": "无法更改该窗口",
      "w.windows.minimize": "最小化",
      "w.windows.maximize": "最大化",
      "w.windows.close": "关闭",
      "w.calendar.join": "加入",
      "w.calendar.joining": "正在电脑上打开会议…",
      "w.calendar.joinFailed": "无法打开会议"
    },
    "catalog": {
      "Open windows": "打开的窗口",
      "The windows open on the computer, like Alt+Tab: tap one to bring it to the front, or minimize, maximize or close it (Windows).": "电脑上打开的窗口，就像 Alt+Tab：点按一个窗口将其置于前台，或将其最小化、最大化或关闭（Windows）。",
      "Allow switching and closing windows from the phone": "允许从手机切换和关闭窗口",
      "Show the window titles (off = only the app names)": "显示窗口标题（关闭 = 仅显示应用名称）",
      "Join button for online meetings (Teams, Meet, Zoom; opens on the computer)": "在线会议的“加入”按钮（Teams、Meet、Zoom；在电脑上打开）"
    }
  },
  "ja": {
    "strings": {
      "w.windows.title": "開いているウィンドウ",
      "w.windows.none": "開いているウィンドウはありません",
      "w.windows.windowsOnly": "Windows パソコンのみ",
      "w.windows.turnOnControl": "このウィジェットの設定で「ウィンドウの切り替えと閉じるを許可」をオンにしてください",
      "w.windows.failed": "ウィンドウを変更できませんでした",
      "w.windows.minimize": "最小化",
      "w.windows.maximize": "最大化",
      "w.windows.close": "閉じる",
      "w.calendar.join": "参加",
      "w.calendar.joining": "パソコンで会議を開いています…",
      "w.calendar.joinFailed": "会議を開けませんでした"
    },
    "catalog": {
      "Open windows": "開いているウィンドウ",
      "The windows open on the computer, like Alt+Tab: tap one to bring it to the front, or minimize, maximize or close it (Windows).": "パソコンで開いているウィンドウを Alt+Tab のように表示：タップで前面に出す、または最小化・最大化・閉じる（Windows）。",
      "Allow switching and closing windows from the phone": "電話からウィンドウの切り替えと閉じるを許可",
      "Show the window titles (off = only the app names)": "ウィンドウのタイトルを表示（オフ = アプリ名のみ）",
      "Join button for online meetings (Teams, Meet, Zoom; opens on the computer)": "オンライン会議の参加ボタン（Teams、Meet、Zoom、パソコンで開きます）"
    }
  },
  "ko": {
    "strings": {
      "w.windows.title": "열린 창",
      "w.windows.none": "열린 창이 없습니다",
      "w.windows.windowsOnly": "Windows 컴퓨터에서만",
      "w.windows.turnOnControl": "이 위젯 설정에서 \"창 전환 및 닫기 허용\"을 켜세요",
      "w.windows.failed": "창을 변경할 수 없습니다",
      "w.windows.minimize": "최소화",
      "w.windows.maximize": "최대화",
      "w.windows.close": "닫기",
      "w.calendar.join": "참가",
      "w.calendar.joining": "컴퓨터에서 회의를 여는 중…",
      "w.calendar.joinFailed": "회의를 열 수 없습니다"
    },
    "catalog": {
      "Open windows": "열린 창",
      "The windows open on the computer, like Alt+Tab: tap one to bring it to the front, or minimize, maximize or close it (Windows).": "컴퓨터에 열린 창을 Alt+Tab처럼 표시: 창을 탭하면 앞으로 가져오고, 최소화·최대화하거나 닫을 수 있습니다(Windows).",
      "Allow switching and closing windows from the phone": "휴대폰에서 창 전환 및 닫기 허용",
      "Show the window titles (off = only the app names)": "창 제목 표시(끄면 앱 이름만)",
      "Join button for online meetings (Teams, Meet, Zoom; opens on the computer)": "온라인 회의 참가 버튼(Teams, Meet, Zoom, 컴퓨터에서 열림)"
    }
  },
  "id": {
    "strings": {
      "w.windows.title": "Jendela terbuka",
      "w.windows.none": "Tidak ada jendela terbuka",
      "w.windows.windowsOnly": "Hanya di komputer Windows",
      "w.windows.turnOnControl": "Aktifkan \"Izinkan beralih dan menutup jendela\" di pengaturan widget ini",
      "w.windows.failed": "Tidak dapat mengubah jendela",
      "w.windows.minimize": "Kecilkan",
      "w.windows.maximize": "Besarkan",
      "w.windows.close": "Tutup",
      "w.calendar.join": "Gabung",
      "w.calendar.joining": "Membuka rapat di komputer…",
      "w.calendar.joinFailed": "Tidak dapat membuka rapat"
    },
    "catalog": {
      "Open windows": "Jendela terbuka",
      "The windows open on the computer, like Alt+Tab: tap one to bring it to the front, or minimize, maximize or close it (Windows).": "Jendela yang terbuka di komputer, seperti Alt+Tab: ketuk salah satunya untuk membawanya ke depan, atau kecilkan, besarkan, atau tutup (Windows).",
      "Allow switching and closing windows from the phone": "Izinkan beralih dan menutup jendela dari ponsel",
      "Show the window titles (off = only the app names)": "Tampilkan judul jendela (mati = hanya nama aplikasi)",
      "Join button for online meetings (Teams, Meet, Zoom; opens on the computer)": "Tombol Gabung untuk rapat online (Teams, Meet, Zoom; terbuka di komputer)"
    }
  },
  "th": {
    "strings": {
      "w.windows.title": "หน้าต่างที่เปิดอยู่",
      "w.windows.none": "ไม่มีหน้าต่างที่เปิดอยู่",
      "w.windows.windowsOnly": "เฉพาะคอมพิวเตอร์ Windows",
      "w.windows.turnOnControl": "เปิด \"อนุญาตให้สลับและปิดหน้าต่าง\" ในการตั้งค่าของวิดเจ็ตนี้",
      "w.windows.failed": "ไม่สามารถเปลี่ยนหน้าต่างได้",
      "w.windows.minimize": "ย่อเล็กสุด",
      "w.windows.maximize": "ขยายใหญ่สุด",
      "w.windows.close": "ปิด",
      "w.calendar.join": "เข้าร่วม",
      "w.calendar.joining": "กำลังเปิดการประชุมบนคอมพิวเตอร์…",
      "w.calendar.joinFailed": "ไม่สามารถเปิดการประชุมได้"
    },
    "catalog": {
      "Open windows": "หน้าต่างที่เปิดอยู่",
      "The windows open on the computer, like Alt+Tab: tap one to bring it to the front, or minimize, maximize or close it (Windows).": "หน้าต่างที่เปิดอยู่บนคอมพิวเตอร์ เหมือน Alt+Tab: แตะหน้าต่างเพื่อนำขึ้นมาด้านหน้า หรือย่อ ขยาย หรือปิด (Windows)",
      "Allow switching and closing windows from the phone": "อนุญาตให้สลับและปิดหน้าต่างจากโทรศัพท์",
      "Show the window titles (off = only the app names)": "แสดงชื่อหน้าต่าง (ปิด = เฉพาะชื่อแอป)",
      "Join button for online meetings (Teams, Meet, Zoom; opens on the computer)": "ปุ่มเข้าร่วมสำหรับการประชุมออนไลน์ (Teams, Meet, Zoom; เปิดบนคอมพิวเตอร์)"
    }
  },
  "uk": {
    "strings": {
      "w.windows.title": "Відкриті вікна",
      "w.windows.none": "Немає відкритих вікон",
      "w.windows.windowsOnly": "Лише на комп’ютерах з Windows",
      "w.windows.turnOnControl": "Увімкніть «Дозволити перемикати й закривати вікна» в налаштуваннях цього віджета",
      "w.windows.failed": "Не вдалося змінити вікно",
      "w.windows.minimize": "Згорнути",
      "w.windows.maximize": "Розгорнути",
      "w.windows.close": "Закрити",
      "w.calendar.join": "Приєднатися",
      "w.calendar.joining": "Нарада відкривається на комп’ютері…",
      "w.calendar.joinFailed": "Не вдалося відкрити нараду"
    },
    "catalog": {
      "Open windows": "Відкриті вікна",
      "The windows open on the computer, like Alt+Tab: tap one to bring it to the front, or minimize, maximize or close it (Windows).": "Вікна, відкриті на комп’ютері, як Alt+Tab: торкніться вікна, щоб вивести його наперед, або згорніть, розгорніть чи закрийте його (Windows).",
      "Allow switching and closing windows from the phone": "Дозволити перемикати й закривати вікна з телефона",
      "Show the window titles (off = only the app names)": "Показувати заголовки вікон (вимк. = лише назви застосунків)",
      "Join button for online meetings (Teams, Meet, Zoom; opens on the computer)": "Кнопка «Приєднатися» для онлайн-нарад (Teams, Meet, Zoom; відкривається на комп’ютері)"
    }
  },
  "hi": {
    "strings": {
      "w.windows.title": "खुली विंडो",
      "w.windows.none": "कोई खुली विंडो नहीं",
      "w.windows.windowsOnly": "केवल Windows कंप्यूटर पर",
      "w.windows.turnOnControl": "इस विजेट की सेटिंग में \"विंडो बदलने और बंद करने की अनुमति दें\" चालू करें",
      "w.windows.failed": "विंडो नहीं बदली जा सकी",
      "w.windows.minimize": "छोटा करें",
      "w.windows.maximize": "बड़ा करें",
      "w.windows.close": "बंद करें",
      "w.calendar.join": "शामिल हों",
      "w.calendar.joining": "कंप्यूटर पर मीटिंग खोली जा रही है…",
      "w.calendar.joinFailed": "मीटिंग नहीं खोली जा सकी"
    },
    "catalog": {
      "Open windows": "खुली विंडो",
      "The windows open on the computer, like Alt+Tab: tap one to bring it to the front, or minimize, maximize or close it (Windows).": "कंप्यूटर पर खुली विंडो, Alt+Tab की तरह: किसी विंडो को सामने लाने के लिए टैप करें, या उसे छोटा, बड़ा या बंद करें (Windows)।",
      "Allow switching and closing windows from the phone": "फ़ोन से विंडो बदलने और बंद करने की अनुमति दें",
      "Show the window titles (off = only the app names)": "विंडो के शीर्षक दिखाएँ (बंद = केवल ऐप के नाम)",
      "Join button for online meetings (Teams, Meet, Zoom; opens on the computer)": "ऑनलाइन मीटिंग के लिए शामिल हों बटन (Teams, Meet, Zoom; कंप्यूटर पर खुलता है)"
    }
  },
  "cs": {
    "strings": {
      "w.windows.title": "Otevřená okna",
      "w.windows.none": "Žádná otevřená okna",
      "w.windows.windowsOnly": "Jen na počítačích s Windows",
      "w.windows.turnOnControl": "Zapněte „Povolit přepínání a zavírání oken“ v nastavení tohoto widgetu",
      "w.windows.failed": "Okno se nepodařilo změnit",
      "w.windows.minimize": "Minimalizovat",
      "w.windows.maximize": "Maximalizovat",
      "w.windows.close": "Zavřít",
      "w.calendar.join": "Připojit se",
      "w.calendar.joining": "Schůzka se otevírá na počítači…",
      "w.calendar.joinFailed": "Schůzku se nepodařilo otevřít"
    },
    "catalog": {
      "Open windows": "Otevřená okna",
      "The windows open on the computer, like Alt+Tab: tap one to bring it to the front, or minimize, maximize or close it (Windows).": "Okna otevřená na počítači, jako Alt+Tab: klepnutím okno přenesete do popředí, nebo ho minimalizujete, maximalizujete či zavřete (Windows).",
      "Allow switching and closing windows from the phone": "Povolit přepínání a zavírání oken z telefonu",
      "Show the window titles (off = only the app names)": "Zobrazovat názvy oken (vypnuto = jen názvy aplikací)",
      "Join button for online meetings (Teams, Meet, Zoom; opens on the computer)": "Tlačítko Připojit se pro online schůzky (Teams, Meet, Zoom; otevře se na počítači)"
    }
  },
  "ar": {
    "strings": {
      "w.windows.title": "النوافذ المفتوحة",
      "w.windows.none": "لا توجد نوافذ مفتوحة",
      "w.windows.windowsOnly": "على حواسيب Windows فقط",
      "w.windows.turnOnControl": "فعّل «السماح بالتبديل بين النوافذ وإغلاقها» في إعدادات هذه الأداة",
      "w.windows.failed": "تعذّر تغيير النافذة",
      "w.windows.minimize": "تصغير",
      "w.windows.maximize": "تكبير",
      "w.windows.close": "إغلاق",
      "w.calendar.join": "انضمام",
      "w.calendar.joining": "جارٍ فتح الاجتماع على الحاسوب…",
      "w.calendar.joinFailed": "تعذّر فتح الاجتماع"
    },
    "catalog": {
      "Open windows": "النوافذ المفتوحة",
      "The windows open on the computer, like Alt+Tab: tap one to bring it to the front, or minimize, maximize or close it (Windows).": "النوافذ المفتوحة على الحاسوب، مثل Alt+Tab: المس نافذة لإحضارها إلى الأمام، أو صغّرها أو كبّرها أو أغلقها (Windows).",
      "Allow switching and closing windows from the phone": "السماح بالتبديل بين النوافذ وإغلاقها من الهاتف",
      "Show the window titles (off = only the app names)": "عرض عناوين النوافذ (إيقاف = أسماء التطبيقات فقط)",
      "Join button for online meetings (Teams, Meet, Zoom; opens on the computer)": "زر انضمام للاجتماعات عبر الإنترنت (Teams وMeet وZoom؛ يُفتح على الحاسوب)"
    }
  },
  "zh-Hant": {
    "strings": {
      "w.windows.title": "開啟的視窗",
      "w.windows.none": "沒有開啟的視窗",
      "w.windows.windowsOnly": "僅限 Windows 電腦",
      "w.windows.turnOnControl": "請在此小工具的設定中開啟「允許切換和關閉視窗」",
      "w.windows.failed": "無法變更該視窗",
      "w.windows.minimize": "最小化",
      "w.windows.maximize": "最大化",
      "w.windows.close": "關閉",
      "w.calendar.join": "加入",
      "w.calendar.joining": "正在電腦上開啟會議…",
      "w.calendar.joinFailed": "無法開啟會議"
    },
    "catalog": {
      "Open windows": "開啟的視窗",
      "The windows open on the computer, like Alt+Tab: tap one to bring it to the front, or minimize, maximize or close it (Windows).": "電腦上開啟的視窗，就像 Alt+Tab：點一下視窗將它移到最前面，或將它最小化、最大化或關閉（Windows）。",
      "Allow switching and closing windows from the phone": "允許從手機切換和關閉視窗",
      "Show the window titles (off = only the app names)": "顯示視窗標題（關閉 = 僅顯示 App 名稱）",
      "Join button for online meetings (Teams, Meet, Zoom; opens on the computer)": "線上會議的「加入」按鈕（Teams、Meet、Zoom；在電腦上開啟）"
    }
  },
  "fa": {
    "strings": {
      "w.windows.title": "پنجره‌های باز",
      "w.windows.none": "پنجره‌ی بازی نیست",
      "w.windows.windowsOnly": "فقط در رایانه‌های Windows",
      "w.windows.turnOnControl": "«اجازه‌ی جابه‌جایی و بستن پنجره‌ها» را در تنظیمات این ابزارک روشن کنید",
      "w.windows.failed": "پنجره تغییر نکرد",
      "w.windows.minimize": "کوچک کردن",
      "w.windows.maximize": "بزرگ کردن",
      "w.windows.close": "بستن",
      "w.calendar.join": "پیوستن",
      "w.calendar.joining": "در حال باز کردن جلسه روی رایانه…",
      "w.calendar.joinFailed": "جلسه باز نشد"
    },
    "catalog": {
      "Open windows": "پنجره‌های باز",
      "The windows open on the computer, like Alt+Tab: tap one to bring it to the front, or minimize, maximize or close it (Windows).": "پنجره‌های باز روی رایانه، مثل Alt+Tab: روی یکی بزنید تا جلو بیاید، یا آن را کوچک، بزرگ یا بسته کنید (Windows).",
      "Allow switching and closing windows from the phone": "اجازه‌ی جابه‌جایی و بستن پنجره‌ها از تلفن",
      "Show the window titles (off = only the app names)": "نمایش عنوان پنجره‌ها (خاموش = فقط نام برنامه‌ها)",
      "Join button for online meetings (Teams, Meet, Zoom; opens on the computer)": "دکمه‌ی پیوستن برای جلسه‌های آنلاین (Teams، Meet، Zoom؛ روی رایانه باز می‌شود)"
    }
  }
}));
