import { defineConfig } from "vitepress";

const repo = "https://github.com/Devroots-Site/ShotPost";

const path = {
    start: "getStarted",
    dev: "development",
    arch: "development/architecture",
};

// When hosting under a sub-path (e.g. GitHub Pages), set `base: '/ShotPost/'` here.
export default defineConfig({
    lang: "de-DE",
    title: "ShotPost",
    description: "Entwickler-Dokumentation zu ShotPost",
    cleanUrls: true,
    // Per-page timestamp from the file's last Git commit (see theme/LastUpdatedBadge.vue).
    lastUpdated: true,
    head: [["link", { rel: "icon", type: "image/svg+xml", href: "/logo.svg" }]],

    themeConfig: {
        logo: "/logo.svg",

        nav: [
            {
                text: "Einstieg",
                link: `/${path.start}/`,
                activeMatch: "^/getStarted/",
            },
            {
                text: "Entwicklung",
                activeMatch: "^/development/",
                items: [
                    { text: "Übersicht", link: `/${path.dev}/` },
                    {
                        text: "Architektur",
                        items: [
                            { text: "Überblick", link: `/${path.arch}/` },
                            { text: "ShotPost.Core", link: `/${path.arch}/core/` },
                            { text: "Synchronisation", link: `/${path.arch}/sync/` },
                            {
                                text: "ShotPost.Desktop",
                                link: `/${path.arch}/desktop/`,
                            },
                        ],
                    },
                ],
            },
            {
                text: "Offizielle Dokus",
                items: [
                    {
                        text: "Avalonia UI",
                        link: "https://docs.avaloniaui.net/",
                    },
                    {
                        text: "CommunityToolkit.Mvvm",
                        link: "https://learn.microsoft.com/dotnet/communitytoolkit/mvvm/",
                    },
                    {
                        text: "MySqlConnector",
                        link: "https://mysqlconnector.net/",
                    },
                    { text: "Dapper", link: "https://www.learndapper.com/" },
                    { text: "CSharpier", link: "https://csharpier.com/" },
                    { text: "VitePress", link: "https://vitepress.dev/" },
                ],
            },
        ],

        sidebar: {
            "/getStarted/": [
                {
                    text: "Einstieg",
                    base: `${path.start}`,
                    items: [
                        { text: "Überblick", link: "/" },
                        { text: "Schnellstart", link: "/fast-start" },
                        { text: "Projektstruktur", link: "/project-structure" },
                        { text: "Test-Server", link: "/testserver" },
                        { text: "TestKit", link: "/testkit" },
                        { text: "Benutzerhandbuch & Screenshots", link: "/user-docs" },
                        { text: "Entwicklungs-Workflow", link: "/workflow" },
                        { text: "Installer & Release", link: "/installer" },
                    ],
                },
            ],
            "/development/": [
                {
                    text: "Entwicklung",
                    items: [
                        { text: "Übersicht", link: `/${path.dev}/` },
                        { text: "Architektur im Überblick", link: `/${path.arch}/` },
                    ],
                },
                {
                    text: "ShotPost.Core",
                    base: `/${path.arch}/core`,
                    collapsed: false,
                    items: [
                        { text: "Überblick", link: "/" },
                        { text: "Datenzugriff (SSMDB2)", link: "/data-access" },
                        { text: "Schemaversionen", link: "/schema-versions" },
                        { text: "Modelle", link: "/models" },
                        { text: "Einstellungen", link: "/settings" },
                        { text: "Payload", link: "/payload" },
                    ],
                },
                {
                    text: "Synchronisation",
                    base: `/${path.arch}/sync`,
                    collapsed: false,
                    items: [
                        { text: "Überblick & Ablauf", link: "/" },
                        { text: "Automatik", link: "/scheduler" },
                        { text: "Was gesendet wird", link: "/server-requests" },
                        { text: "Lokaler Store (SQLite)", link: "/store" },
                    ],
                },
                {
                    text: "ShotPost.Desktop",
                    base: `/${path.arch}/desktop`,
                    collapsed: false,
                    items: [
                        { text: "Überblick & Programmstart", link: "/" },
                        { text: "Navigation", link: "/navigation" },
                        { text: "Seiten", link: "/pages" },
                        { text: "Einstellungen & Theme", link: "/settings-theme" },
                        { text: "Layout & Styles", link: "/layout-styles" },
                    ],
                },
            ],
            "/framework/": [
                {
                    text: "Framework",
                    items: [
                        { text: "Avalonia in Kürze", link: "/framework/" },
                        {
                            text: "MVVM mit dem Toolkit",
                            link: "/framework/mvvm",
                        },
                        {
                            text: "Rezept: neue Seite",
                            link: "/framework/new-page",
                        },
                    ],
                },
            ],
        },

        socialLinks: [{ icon: "github", link: repo }],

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
        footer: { message: "ShotPost – Entwickler-Dokumentation" },
    },
});
