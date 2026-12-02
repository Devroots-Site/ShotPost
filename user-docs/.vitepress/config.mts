import { defineConfig } from "vitepress";

// User manual for ShotPost (separate from the developer docs under docs/).
// When hosting under a sub-path (e.g. GitHub Pages), set `base: '/ShotPost/handbuch/'` here.
export default defineConfig({
    lang: "de-DE",
    title: "ShotPost Handbuch",
    description: "Bedienung, Einrichtung und Fehlersuche für ShotPost",
    cleanUrls: true,
    lastUpdated: true,
    head: [["link", { rel: "icon", type: "image/svg+xml", href: "/logo.svg" }]],

    themeConfig: {
        logo: "/logo.svg",
        siteTitle: "ShotPost Handbuch",

        nav: [
            { text: "Erste Schritte", link: "/installation", activeMatch: "^/(installation|setup)" },
            { text: "Bedienung", link: "/guide/home", activeMatch: "^/(guide|settings)/" },
            { text: "Hilfe bei Problemen", link: "/help/", activeMatch: "^/help/" },
        ],

        sidebar: [
            {
                text: "Erste Schritte",
                items: [
                    { text: "Was ist ShotPost?", link: "/overview" },
                    { text: "Installieren & aktualisieren", link: "/installation" },
                    { text: "Ersteinrichtung", link: "/setup" },
                ],
            },
            {
                text: "Seiten der App",
                items: [
                    { text: "Aufbau des Fensters", link: "/guide/window" },
                    { text: "Start", link: "/guide/home" },
                    { text: "Tag nachsenden", link: "/guide/resend-day" },
                    { text: "Meyton-Daten", link: "/guide/meyton-data" },
                ],
            },
            {
                text: "Einstellungen",
                items: [
                    { text: "Überblick", link: "/settings/" },
                    { text: "Datenbank", link: "/settings/database" },
                    { text: "Server", link: "/settings/server" },
                    { text: "Synchronisation", link: "/settings/sync" },
                    { text: "Daten", link: "/settings/data" },
                    { text: "Darstellung", link: "/settings/appearance" },
                ],
            },
            {
                text: "Hintergrund",
                items: [{ text: "So arbeitet der Sync", link: "/sync-explained" }],
            },
            {
                text: "Hilfe bei Problemen",
                items: [
                    { text: "Fehlersuche", link: "/help/" },
                    { text: "Logdateien", link: "/help/logs" },
                    { text: "Fehlermeldungen", link: "/help/messages" },
                    { text: "Datenordner", link: "/help/data-folder" },
                ],
            },
        ],

        socialLinks: [{ icon: "github", link: "https://github.com/Devroots-Site/ShotPost" }],

        search: {
            provider: "local",
            options: {
                translations: {
                    button: { buttonText: "Suchen", buttonAriaLabel: "Suchen" },
                    modal: {
                        displayDetails: "Details anzeigen",
                        resetButtonTitle: "Suche zurücksetzen",
                        backButtonTitle: "Suche schließen",
                        noResultsText: "Keine Treffer für",
                        footer: {
                            selectText: "auswählen",
                            navigateText: "navigieren",
                            closeText: "schließen",
                        },
                    },
                },
            },
        },

        lastUpdated: {
            text: "Zuletzt aktualisiert",
            formatOptions: { dateStyle: "medium", timeStyle: "short" },
        },
        outline: { label: "Auf dieser Seite", level: [2, 3] },
        docFooter: { prev: "Vorherige Seite", next: "Nächste Seite" },
        returnToTopLabel: "Nach oben",
        sidebarMenuLabel: "Menü",
        darkModeSwitchLabel: "Darstellung",
        lightModeSwitchTitle: "Zum hellen Design wechseln",
        darkModeSwitchTitle: "Zum dunklen Design wechseln",
        footer: { message: "ShotPost – Benutzerhandbuch" },
    },
});
