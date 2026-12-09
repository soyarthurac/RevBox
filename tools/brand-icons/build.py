import json, re, sys
si_dir, dv_dir, out = sys.argv[1], sys.argv[2], sys.argv[3]
si = {e['slug']: e for e in json.load(open(f'{si_dir}/data/simple-icons.json'))}
# id, source ("si:slug" or "dv:name/file:hex"), exe names, boundary matches over "cmd args", extra labels
B = [
 ('vscode','dv:vscode/vscode-plain.svg:007ACC','Visual Studio Code',['code','code-insiders','codium','vscodium'],['visualstudiocode','visual studio code','vscode:','com.visualstudio.code','vscodium'],['vs code','vscode','code']),
 ('visualstudio','dv:visualstudio/visualstudio-plain.svg:5C2D91','Visual Studio',['devenv'],['visual studio(?! code)'],[]),
 ('cursor','si:cursor',None,['cursor'],['cursor:','cursor\\.com'],[]),
 ('sublimetext','si:sublimetext',None,['sublime_text','subl'],['sublime text'],['sublime']),
 ('neovim','si:neovim',None,['nvim','nvim-qt','neovide'],[],[]),
 ('vim','si:vim',None,['vim','gvim'],[],[]),
 ('intellijidea','si:intellijidea',None,['idea','idea64','intellij-idea-ultimate','intellij-idea-community'],['intellij idea'],['intellij']),
 ('pycharm','si:pycharm',None,['pycharm','pycharm64'],[],[]),
 ('webstorm','si:webstorm',None,['webstorm','webstorm64'],[],[]),
 ('androidstudio','si:androidstudio',None,['studio64','android-studio'],['android studio'],[]),
 ('jetbrains','si:jetbrains',None,['jetbrains-toolbox'],['jetbrains toolbox'],[]),
 ('github','si:github',None,['githubdesktop','github-desktop'],['github\\.com','github desktop','x-github-client:'],[]),
 ('docker','si:docker',None,['docker desktop'],['docker desktop','docker\\.com'],[]),
 ('postman','si:postman',None,['postman'],['postman\\.com'],[]),
 ('youtubemusic','si:youtubemusic',None,['youtube music'],['music\\.youtube\\.com','youtube music'],[]),
 ('youtube','si:youtube',None,[],['youtube\\.com','youtu\\.be'],[]),
 ('spotify','si:spotify',None,['spotify'],['spotify','spotify:','spotify\\.com','spotifyab\\.spotifymusic','com\\.spotify\\.client'],[]),
 ('applemusic','si:applemusic',None,[],['music\\.apple\\.com','applemusic','-a music$'],[]),
 ('soundcloud','si:soundcloud',None,[],['soundcloud\\.com'],[]),
 ('deezer','si:deezer',None,['deezer'],['deezer\\.com','deezer:'],[]),
 ('tidal','si:tidal',None,['tidal'],['tidal\\.com','tidal:'],[]),
 ('netflix','si:netflix',None,[],['netflix\\.com','netflix:'],[]),
 ('twitch','si:twitch',None,[],['twitch\\.tv','twitch:'],[]),
 ('plex','si:plex',None,['plex','plex htpc'],['plex\\.tv','app\\.plex\\.tv'],[]),
 ('jellyfin','si:jellyfin',None,['jellyfin','jellyfin media player','jellyfinmediaplayer'],['jellyfin'],[]),
 ('kodi','si:kodi',None,['kodi'],[],[]),
 ('vlcmediaplayer','si:vlcmediaplayer',None,['vlc'],['vlc media player','org\\.videolan\\.vlc'],['vlc']),
 ('obsstudio','si:obsstudio',None,['obs64','obs','obs-studio'],['obs studio','com\\.obsproject\\.studio'],['obs']),
 ('googlechrome','si:googlechrome',None,['chrome','google-chrome','google-chrome-stable','chromium','chromium-browser'],['google chrome','googlechrome:'],['chrome']),
 ('firefoxbrowser','si:firefoxbrowser',None,['firefox','firefox-esr'],['firefox','org\\.mozilla\\.firefox'],[]),
 ('brave','si:brave',None,['brave','brave-browser'],['brave browser','com\\.brave\\.browser'],[]),
 ('opera','si:opera',None,['opera'],['opera gx','opera\\.com'],['opera gx']),
 ('vivaldi','si:vivaldi',None,['vivaldi','vivaldi-stable'],[],[]),
 ('arc','si:arc',None,[],['arc\\.net','thebrowsercompany','-a arc$'],[]),
 ('thunderbird','si:thunderbird',None,['thunderbird'],['org\\.mozilla\\.thunderbird'],[]),
 ('gmail','si:gmail',None,[],['mail\\.google\\.com','gmail\\.com'],[]),
 ('googlecalendar','si:googlecalendar',None,[],['calendar\\.google\\.com'],[]),
 ('googledrive','si:googledrive',None,['googledrivefs'],['drive\\.google\\.com','google drive'],[]),
 ('googlemeet','si:googlemeet',None,[],['meet\\.google\\.com'],[]),
 ('googlemaps','si:googlemaps',None,[],['maps\\.google\\.com','google\\.com/maps'],[]),
 ('googlephotos','si:googlephotos',None,[],['photos\\.google\\.com'],[]),
 ('googlegemini','si:googlegemini',None,[],['gemini\\.google\\.com'],['gemini']),
 ('claude','si:claude',None,['claude'],['claude\\.ai','claude:'],[]),
 ('perplexity','si:perplexity',None,['perplexity'],['perplexity\\.ai'],[]),
 ('discord','si:discord',None,['discord','discordptb','discordcanary'],['discord:','discord\\.exe','discord\\.com','discord\\.gg','discordapp','com\\.discordapp\\.discord'],[]),
 ('slack','dv:slack/slack-plain.svg:4A154B','Slack',['slack'],['slack:','slack\\.com','com\\.slack\\.slack'],[]),
 ('whatsapp','si:whatsapp',None,['whatsapp'],['whatsapp:','web\\.whatsapp\\.com','whatsappdesktop','5319275a\\.whatsappdesktop'],[]),
 ('telegram','si:telegram',None,['telegram','telegram-desktop'],['tg:','t\\.me','web\\.telegram\\.org','telegramdesktop','org\\.telegram\\.desktop'],[]),
 ('signal','si:signal',None,['signal','signal-desktop'],['sgnl:','org\\.signal\\.signal'],[]),
 ('messenger','si:messenger',None,['messenger'],['messenger\\.com'],[]),
 ('zoom','si:zoom',None,['zoom','zoom.us'],['zoommtg:','zoom\\.us'],[]),
 ('reddit','si:reddit',None,[],['reddit\\.com'],[]),
 ('x','si:x',None,[],['x\\.com','twitter\\.com'],['twitter']),
 ('instagram','si:instagram',None,[],['instagram\\.com'],[]),
 ('facebook','si:facebook',None,[],['facebook\\.com','fb\\.com'],[]),
 ('tiktok','si:tiktok',None,[],['tiktok\\.com'],[]),
 ('notion','si:notion',None,['notion'],['notion:','notion\\.so','notion\\.com'],[]),
 ('obsidian','si:obsidian',None,['obsidian'],['obsidian:','md\\.obsidian'],[]),
 ('evernote','si:evernote',None,['evernote'],['evernote\\.com'],[]),
 ('todoist','si:todoist',None,['todoist'],['todoist:','todoist\\.com'],[]),
 ('trello','si:trello',None,[],['trello\\.com'],[]),
 ('jira','si:jira',None,[],['atlassian\\.net','jira'],[]),
 ('linear','si:linear',None,['linear'],['linear:','linear\\.app'],[]),
 ('asana','si:asana',None,[],['asana\\.com'],[]),
 ('clickup','si:clickup',None,['clickup'],['clickup\\.com'],[]),
 ('miro','si:miro',None,['miro'],['miro\\.com'],[]),
 ('figma','si:figma',None,['figma','figma-linux'],['figma:','figma\\.com'],[]),
 ('blender','si:blender',None,['blender','blender-launcher'],['org\\.blender\\.blender'],[]),
 ('gimp','si:gimp',None,['gimp','gimp-2.10','gimp-3.0'],['org\\.gimp\\.gimp'],[]),
 ('inkscape','si:inkscape',None,['inkscape'],['org\\.inkscape\\.inkscape'],[]),
 ('krita','si:krita',None,['krita'],['org\\.kde\\.krita'],[]),
 ('audacity','si:audacity',None,['audacity'],['org\\.audacityteam\\.audacity'],[]),
 ('davinciresolve','si:davinciresolve',None,['resolve'],['davinci resolve'],['davinci']),
 ('libreoffice','si:libreoffice',None,['soffice','libreoffice','scalc','swriter'],['org\\.libreoffice\\.libreoffice'],[]),
 ('onlyoffice','si:onlyoffice',None,['desktopeditors','onlyoffice-desktopeditors'],[],[]),
 ('dropbox','si:dropbox',None,['dropbox'],['dropbox\\.com'],[]),
 ('icloud','si:icloud',None,['icloud','icloudhome'],['icloud\\.com'],[]),
 ('protonmail','si:protonmail',None,['proton mail'],['mail\\.proton\\.me','protonmail'],['proton mail']),
 ('bitwarden','si:bitwarden',None,['bitwarden'],['bitwarden\\.com','vault\\.bitwarden'],[]),
 ('1password','si:1password',None,['1password'],['1password\\.com','onepassword:'],[]),
 ('qbittorrent','si:qbittorrent',None,['qbittorrent'],['org\\.qbittorrent'],[]),
 ('steam','si:steam',None,['steam','steamwebhelper'],['steam:','store\\.steampowered\\.com','steamcommunity\\.com','com\\.valvesoftware\\.steam'],[]),
 ('epicgames','si:epicgames',None,['epicgameslauncher'],['com\\.epicgames\\.launcher:','epicgames\\.com','epic games'],['epic games']),
 ('battledotnet','si:battledotnet',None,['battle.net','battle.net launcher'],['battlenet:','battle\\.net'],['battle.net']),
 ('ea','si:ea',None,['eadesktop','ea app'],['origin2:','link2ea:','ea\\.com'],['ea app']),
 ('ubisoft','si:ubisoft',None,['upc','ubisoftconnect','uplay'],['uplay:','ubisoft-connect','ubisoft connect'],['ubisoft connect']),
 ('retroarch','si:retroarch',None,['retroarch'],['org\\.libretro\\.retroarch'],[]),
 ('godotengine','si:godotengine',None,['godot'],[],['godot']),
 ('unity','si:unity',None,['unity','unity hub','unityhub'],['unityhub:','unity hub'],['unity hub']),
 ('unrealengine','si:unrealengine',None,['unrealeditor','ue4editor'],['unreal engine','com\\.epicgames\\.launcher://ue'],['unreal']),
 ('homeassistant','si:homeassistant',None,[],['homeassistant','home-assistant','homeassistant\\.local','nabu\\.casa','\\:8123'],[]),
]
def si_entry(slug):
    e=si[slug]; svg=open(f'{si_dir}/icons/{slug}.svg').read()
    d=re.search(r'<path d="([^"]+)"',svg).group(1)
    return e['title'], e['hex'], '0 0 24 24', f'<path d="{d}"/>'
def dv_entry(spec):
    path,hexv=spec.rsplit(':',1); svg=open(f'{dv_dir}/icons/{path}').read()
    vb=re.search(r'viewBox="([^"]+)"',svg).group(1)
    inner=re.sub(r'^.*?<svg[^>]*>|</svg>\s*$','',svg,flags=re.S)
    inner=re.sub(r'\s(fill|class|style)="[^"]*"','',inner)
    return None, hexv, vb, inner.strip()
res=[]
for id_,src,title,exe,match,labels in B:
    kind,rest=src.split(':',1)
    t,h,vb,inner = si_entry(rest) if kind=='si' else dv_entry(rest)
    title = title or t
    for m in match: re.compile(m)
    res.append(dict(id=id_,title=title,hex=h,viewBox=vb,svg=inner,exe=exe,match=match,labels=sorted({title.lower(),*labels})))
json.dump(res,open(out,'w'),ensure_ascii=False,indent=1)
print(len(res),'brands')
