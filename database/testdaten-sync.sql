-- =====================================================================
-- Testdaten fuer den Sync (alle SSMDB2-Versionen V5-V9)
--
-- Zeitstempel sind relativ zu NOW(), damit die Daten beim Einspielen immer
-- "heute" sind. Mehrfach einspielbar: vorhandene Testscheiben (ID >= 100)
-- werden vorher geloescht. Die Scheibe ID 1 aus dem Grunddump bleibt.
--
-- Einspielen (Beispiel V9):
--   docker exec -i shotpost-ssmdb-v9 mariadb -ushotpost -pshotpost ssmdb2_v9 < Database/testdaten-sync.sql
--
--   ID      Tag            Zweck
--   101-106 heute          normale Scheiben (neu -> werden gesendet)
--   103,105 heute          mit Probeschuessen (Stellung 0)
--   107     heute, jetzt   "Schuetze schiesst noch" -> 60 s zurueckgestellt
--   108     heute          Zeitstempel leer -> Tag ueber Startzeit
--   201-203 gestern        fuer den manuellen Sync / Nachzuegler nach Mitternacht
--   301-302 vor 3 Tagen    fuer den manuellen Sync eines bestimmten Tages
--
-- Aenderung simulieren: Database/testdaten-aenderung.sql
-- =====================================================================

DELETE FROM `Treffer`  WHERE `ScheibenID` >= 100;
DELETE FROM `Serien`   WHERE `ScheibenID` >= 100;
DELETE FROM `Scheiben` WHERE `ScheibenID` >= 100;

-- Heute
INSERT INTO `Scheiben` (`ScheibenID`, `Starterliste`, `StarterlistenID`, `Startzeit`, `StartNr`,
  `Nachname`, `Vorname`, `Geschlecht`, `Land`, `SportpassID`, `StandNr`, `Disziplin`, `DisziplinID`,
  `Klasse`, `KlassenID`, `Verein`, `VereinsID`, `Mannschaft`, `MannschaftsID`, `Rangliste`, `RanglistenID`,
  `Gruppe`, `GruppenID`, `Status`, `Trefferzahl`, `TotalRing`, `TotalRing01`, `BesterTeiler01`, `Zeitstempel`)
VALUES (101, 'Sync-Test', 2, NOW() - INTERVAL 5820 SECOND, 101, 'Mueller', 'Anna', 'female', 'GER', 9000101,
  1, 'LG 10m 20 Schuss', 10110020, 'Damen', 1,
  'SV Testhausen', 7, 'SV Testhausen 1', 1, 'Vereinsmeisterschaft', 3,
  'Gruppe A', 1, 'S', 20, 180, 1921, 8, NOW() - INTERVAL 4800 SECOND);
INSERT INTO `Serien` (`ScheibenID`, `Stellung`, `Serie`, `Ring`, `Ring01`) VALUES
  (101, 1, 1, 90, 958),
  (101, 1, 2, 90, 963);
INSERT INTO `Treffer` (`ScheibenID`, `Stellung`, `Treffer`, `x`, `y`, `Innenzehner`, `Wertung`, `Text`, `Ring`, `Ring01`, `Teiler01`, `Teiler001`, `Zeitstempel`, `Millisekunden`) VALUES
  (101, 1, 1, -204, -331, 1, 1, '10.6', 10, 106, 164, 1643, NOW() - INTERVAL 5700 SECOND, 980),
  (101, 1, 2, 663, -211, 0, 1, '8.9', 8, 89, 109, 1091, NOW() - INTERVAL 5655 SECOND, 389),
  (101, 1, 3, -702, -165, 0, 1, '8.6', 8, 86, 872, 8725, NOW() - INTERVAL 5610 SECOND, 618),
  (101, 1, 4, -359, 752, 1, 1, '10.9', 10, 109, 49, 497, NOW() - INTERVAL 5565 SECOND, 549),
  (101, 1, 5, -645, -125, 0, 1, '9.4', 9, 94, 85, 858, NOW() - INTERVAL 5520 SECOND, 300),
  (101, 1, 6, 798, 387, 0, 1, '9.3', 9, 93, 638, 6385, NOW() - INTERVAL 5475 SECOND, 591),
  (101, 1, 7, -507, 542, 0, 1, '9.3', 9, 93, 76, 760, NOW() - INTERVAL 5430 SECOND, 677),
  (101, 1, 8, -434, 683, 0, 1, '9.0', 9, 90, 301, 3011, NOW() - INTERVAL 5385 SECOND, 875),
  (101, 1, 9, -424, 874, 1, 1, '10.9', 10, 109, 108, 1086, NOW() - INTERVAL 5340 SECOND, 284),
  (101, 1, 10, 28, 401, 0, 1, '8.9', 8, 89, 859, 8595, NOW() - INTERVAL 5295 SECOND, 166),
  (101, 1, 11, -142, -173, 1, 1, '10.7', 10, 107, 219, 2194, NOW() - INTERVAL 5250 SECOND, 718),
  (101, 1, 12, 499, 427, 1, 1, '10.9', 10, 109, 78, 789, NOW() - INTERVAL 5205 SECOND, 650),
  (101, 1, 13, -550, 193, 0, 1, '10.3', 10, 103, 751, 7513, NOW() - INTERVAL 5160 SECOND, 167),
  (101, 1, 14, 46, -123, 0, 1, '8.8', 8, 88, 281, 2818, NOW() - INTERVAL 5115 SECOND, 224),
  (101, 1, 15, 502, -236, 1, 1, '10.4', 10, 104, 868, 8680, NOW() - INTERVAL 5070 SECOND, 234),
  (101, 1, 16, 783, -835, 0, 1, '9.9', 9, 99, 829, 8295, NOW() - INTERVAL 5025 SECOND, 410),
  (101, 1, 17, -352, -765, 0, 1, '8.7', 8, 87, 221, 2219, NOW() - INTERVAL 4980 SECOND, 897),
  (101, 1, 18, 570, -256, 0, 1, '8.6', 8, 86, 222, 2227, NOW() - INTERVAL 4935 SECOND, 405),
  (101, 1, 19, 416, 39, 0, 1, '8.8', 8, 88, 151, 1514, NOW() - INTERVAL 4890 SECOND, 142),
  (101, 1, 20, -395, 625, 0, 1, '9.2', 9, 92, 579, 5798, NOW() - INTERVAL 4845 SECOND, 269);

INSERT INTO `Scheiben` (`ScheibenID`, `Starterliste`, `StarterlistenID`, `Startzeit`, `StartNr`,
  `Nachname`, `Vorname`, `Geschlecht`, `Land`, `SportpassID`, `StandNr`, `Disziplin`, `DisziplinID`,
  `Klasse`, `KlassenID`, `Verein`, `VereinsID`, `Mannschaft`, `MannschaftsID`, `Rangliste`, `RanglistenID`,
  `Gruppe`, `GruppenID`, `Status`, `Trefferzahl`, `TotalRing`, `TotalRing01`, `BesterTeiler01`, `Zeitstempel`)
VALUES (102, 'Sync-Test', 2, NOW() - INTERVAL 5520 SECOND, 102, 'Schmidt', 'Lukas', 'male', 'GER', 9000102,
  2, 'LP 10m 20 Schuss', 20110020, 'Herren', 2,
  'SV Testhausen', 7, 'SV Testhausen 2', 2, 'Vereinsmeisterschaft', 3,
  'Gruppe B', 2, 'S', 20, 184, 1947, 10, NOW() - INTERVAL 4500 SECOND);
INSERT INTO `Serien` (`ScheibenID`, `Stellung`, `Serie`, `Ring`, `Ring01`) VALUES
  (102, 1, 1, 95, 997),
  (102, 1, 2, 89, 950);
INSERT INTO `Treffer` (`ScheibenID`, `Stellung`, `Treffer`, `x`, `y`, `Innenzehner`, `Wertung`, `Text`, `Ring`, `Ring01`, `Teiler01`, `Teiler001`, `Zeitstempel`, `Millisekunden`) VALUES
  (102, 1, 1, -10, -577, 1, 1, '10.9', 10, 109, 469, 4690, NOW() - INTERVAL 5400 SECOND, 976),
  (102, 1, 2, 578, 893, 1, 1, '10.4', 10, 104, 741, 7414, NOW() - INTERVAL 5355 SECOND, 995),
  (102, 1, 3, 125, 660, 0, 1, '9.9', 9, 99, 187, 1878, NOW() - INTERVAL 5310 SECOND, 934),
  (102, 1, 4, -683, 882, 1, 1, '10.4', 10, 104, 645, 6454, NOW() - INTERVAL 5265 SECOND, 861),
  (102, 1, 5, 408, 139, 0, 1, '9.8', 9, 98, 628, 6283, NOW() - INTERVAL 5220 SECOND, 156),
  (102, 1, 6, -135, 661, 0, 1, '9.7', 9, 97, 170, 1708, NOW() - INTERVAL 5175 SECOND, 976),
  (102, 1, 7, 694, 186, 0, 1, '9.3', 9, 93, 5, 59, NOW() - INTERVAL 5130 SECOND, 331),
  (102, 1, 8, 100, -861, 0, 1, '9.0', 9, 90, 119, 1195, NOW() - INTERVAL 5085 SECOND, 899),
  (102, 1, 9, 803, 752, 0, 1, '10.2', 10, 102, 319, 3193, NOW() - INTERVAL 5040 SECOND, 59),
  (102, 1, 10, -407, 898, 0, 1, '10.1', 10, 101, 585, 5851, NOW() - INTERVAL 4995 SECOND, 87),
  (102, 1, 11, 598, 95, 0, 1, '8.8', 8, 88, 840, 8401, NOW() - INTERVAL 4950 SECOND, 778),
  (102, 1, 12, 190, 668, 0, 1, '8.7', 8, 87, 133, 1332, NOW() - INTERVAL 4905 SECOND, 675),
  (102, 1, 13, 73, 225, 0, 1, '8.9', 8, 89, 174, 1744, NOW() - INTERVAL 4860 SECOND, 540),
  (102, 1, 14, 886, 342, 0, 1, '9.0', 9, 90, 438, 4383, NOW() - INTERVAL 4815 SECOND, 951),
  (102, 1, 15, 204, 646, 1, 1, '10.6', 10, 106, 752, 7523, NOW() - INTERVAL 4770 SECOND, 730),
  (102, 1, 16, -262, -83, 0, 1, '9.1', 9, 91, 692, 6925, NOW() - INTERVAL 4725 SECOND, 448),
  (102, 1, 17, 159, 24, 1, 1, '10.7', 10, 107, 128, 1283, NOW() - INTERVAL 4680 SECOND, 230),
  (102, 1, 18, -769, -208, 0, 1, '9.9', 9, 99, 26, 269, NOW() - INTERVAL 4635 SECOND, 567),
  (102, 1, 19, -429, 305, 1, 1, '10.5', 10, 105, 230, 2300, NOW() - INTERVAL 4590 SECOND, 72),
  (102, 1, 20, 549, 392, 0, 1, '8.8', 8, 88, 65, 653, NOW() - INTERVAL 4545 SECOND, 69);

INSERT INTO `Scheiben` (`ScheibenID`, `Starterliste`, `StarterlistenID`, `Startzeit`, `StartNr`,
  `Nachname`, `Vorname`, `Geschlecht`, `Land`, `SportpassID`, `StandNr`, `Disziplin`, `DisziplinID`,
  `Klasse`, `KlassenID`, `Verein`, `VereinsID`, `Mannschaft`, `MannschaftsID`, `Rangliste`, `RanglistenID`,
  `Gruppe`, `GruppenID`, `Status`, `Trefferzahl`, `TotalRing`, `TotalRing01`, `BesterTeiler01`, `Zeitstempel`)
VALUES (103, 'Sync-Test', 2, NOW() - INTERVAL 4920 SECOND, 103, 'Weber', 'Sophie', 'female', 'GER', 9000103,
  3, 'KK 50m liegend 30 Schuss', 40180030, 'Damen', 1,
  'SV Testhausen', 7, 'SV Testhausen 1', 1, 'Vereinsmeisterschaft', 3,
  'Gruppe A', 1, 'S', 30, 281, 2968, 12, NOW() - INTERVAL 3360 SECOND);
INSERT INTO `Serien` (`ScheibenID`, `Stellung`, `Serie`, `Ring`, `Ring01`) VALUES
  (103, 1, 1, 96, 995),
  (103, 1, 2, 92, 974),
  (103, 1, 3, 93, 999);
INSERT INTO `Treffer` (`ScheibenID`, `Stellung`, `Treffer`, `x`, `y`, `Innenzehner`, `Wertung`, `Text`, `Ring`, `Ring01`, `Teiler01`, `Teiler001`, `Zeitstempel`, `Millisekunden`) VALUES
  (103, 0, 1, 85, -463, 0, 1, '8.9', 8, 89, 890, 8906, NOW() - INTERVAL 4800 SECOND, 924),
  (103, 0, 2, -780, -563, 0, 1, '9.8', 9, 98, 393, 3930, NOW() - INTERVAL 4770 SECOND, 399),
  (103, 0, 3, -357, 705, 0, 1, '9.0', 9, 90, 808, 8087, NOW() - INTERVAL 4740 SECOND, 292),
  (103, 1, 1, -34, 526, 0, 1, '10.2', 10, 102, 753, 7538, NOW() - INTERVAL 4710 SECOND, 677),
  (103, 1, 2, 571, 96, 0, 1, '9.3', 9, 93, 163, 1633, NOW() - INTERVAL 4665 SECOND, 303),
  (103, 1, 3, -455, -781, 0, 1, '9.4', 9, 94, 598, 5988, NOW() - INTERVAL 4620 SECOND, 62),
  (103, 1, 4, 631, -258, 1, 1, '10.7', 10, 107, 63, 630, NOW() - INTERVAL 4575 SECOND, 598),
  (103, 1, 5, 76, 129, 0, 1, '10.1', 10, 101, 878, 8788, NOW() - INTERVAL 4530 SECOND, 161),
  (103, 1, 6, -784, 140, 0, 1, '9.2', 9, 92, 87, 872, NOW() - INTERVAL 4485 SECOND, 70),
  (103, 1, 7, 318, -761, 0, 1, '10.3', 10, 103, 696, 6963, NOW() - INTERVAL 4440 SECOND, 413),
  (103, 1, 8, -655, 266, 0, 1, '9.0', 9, 90, 257, 2579, NOW() - INTERVAL 4395 SECOND, 608),
  (103, 1, 9, -819, 368, 1, 1, '10.9', 10, 109, 88, 886, NOW() - INTERVAL 4350 SECOND, 673),
  (103, 1, 10, 295, 257, 1, 1, '10.4', 10, 104, 540, 5405, NOW() - INTERVAL 4305 SECOND, 957),
  (103, 1, 11, -366, -482, 1, 1, '10.4', 10, 104, 690, 6905, NOW() - INTERVAL 4260 SECOND, 244),
  (103, 1, 12, -357, -90, 0, 1, '10.1', 10, 101, 139, 1394, NOW() - INTERVAL 4215 SECOND, 468),
  (103, 1, 13, -253, 639, 0, 1, '9.3', 9, 93, 79, 790, NOW() - INTERVAL 4170 SECOND, 469),
  (103, 1, 14, 372, 253, 0, 1, '10.1', 10, 101, 107, 1071, NOW() - INTERVAL 4125 SECOND, 550),
  (103, 1, 15, -464, 136, 0, 1, '9.9', 9, 99, 276, 2762, NOW() - INTERVAL 4080 SECOND, 955),
  (103, 1, 16, -186, -760, 0, 1, '9.2', 9, 92, 255, 2555, NOW() - INTERVAL 4035 SECOND, 291),
  (103, 1, 17, -577, -3, 0, 1, '8.9', 8, 89, 858, 8588, NOW() - INTERVAL 3990 SECOND, 720),
  (103, 1, 18, -281, 352, 0, 1, '8.9', 8, 89, 831, 8318, NOW() - INTERVAL 3945 SECOND, 8),
  (103, 1, 19, 467, 773, 1, 1, '10.7', 10, 107, 572, 5724, NOW() - INTERVAL 3900 SECOND, 954),
  (103, 1, 20, 458, -688, 0, 1, '9.9', 9, 99, 142, 1424, NOW() - INTERVAL 3855 SECOND, 118),
  (103, 1, 21, -681, 620, 0, 1, '9.7', 9, 97, 571, 5712, NOW() - INTERVAL 3810 SECOND, 278),
  (103, 1, 22, -323, 338, 0, 1, '9.9', 9, 99, 220, 2205, NOW() - INTERVAL 3765 SECOND, 208),
  (103, 1, 23, 507, 398, 0, 1, '9.9', 9, 99, 878, 8784, NOW() - INTERVAL 3720 SECOND, 517),
  (103, 1, 24, 100, -386, 0, 1, '10.0', 10, 100, 871, 8710, NOW() - INTERVAL 3675 SECOND, 94),
  (103, 1, 25, 399, -33, 1, 1, '10.9', 10, 109, 854, 8544, NOW() - INTERVAL 3630 SECOND, 45),
  (103, 1, 26, -893, -217, 0, 1, '8.7', 8, 87, 794, 7942, NOW() - INTERVAL 3585 SECOND, 652),
  (103, 1, 27, -364, -570, 1, 1, '10.7', 10, 107, 764, 7647, NOW() - INTERVAL 3540 SECOND, 564),
  (103, 1, 28, 545, -25, 1, 1, '10.6', 10, 106, 579, 5790, NOW() - INTERVAL 3495 SECOND, 114),
  (103, 1, 29, -746, 515, 1, 1, '10.6', 10, 106, 157, 1578, NOW() - INTERVAL 3450 SECOND, 36),
  (103, 1, 30, 809, -144, 0, 1, '8.9', 8, 89, 601, 6018, NOW() - INTERVAL 3405 SECOND, 151);

INSERT INTO `Scheiben` (`ScheibenID`, `Starterliste`, `StarterlistenID`, `Startzeit`, `StartNr`,
  `Nachname`, `Vorname`, `Geschlecht`, `Land`, `SportpassID`, `StandNr`, `Disziplin`, `DisziplinID`,
  `Klasse`, `KlassenID`, `Verein`, `VereinsID`, `Mannschaft`, `MannschaftsID`, `Rangliste`, `RanglistenID`,
  `Gruppe`, `GruppenID`, `Status`, `Trefferzahl`, `TotalRing`, `TotalRing01`, `BesterTeiler01`, `Zeitstempel`)
VALUES (104, 'Sync-Test', 2, NOW() - INTERVAL 4320 SECOND, 104, 'Fischer', 'Jonas', 'male', 'GER', 9000104,
  4, 'LG 10m Auflage 30 Schuss', 10410030, 'Herren', 2,
  'SV Testhausen', 7, 'SV Testhausen 2', 2, 'Vereinsmeisterschaft', 3,
  'Gruppe B', 2, 'S', 30, 274, 2907, 17, NOW() - INTERVAL 2850 SECOND);
INSERT INTO `Serien` (`ScheibenID`, `Stellung`, `Serie`, `Ring`, `Ring01`) VALUES
  (104, 1, 1, 89, 944),
  (104, 1, 2, 93, 983),
  (104, 1, 3, 92, 980);
INSERT INTO `Treffer` (`ScheibenID`, `Stellung`, `Treffer`, `x`, `y`, `Innenzehner`, `Wertung`, `Text`, `Ring`, `Ring01`, `Teiler01`, `Teiler001`, `Zeitstempel`, `Millisekunden`) VALUES
  (104, 1, 1, -844, -664, 0, 1, '9.9', 9, 99, 272, 2722, NOW() - INTERVAL 4200 SECOND, 594),
  (104, 1, 2, -357, -822, 0, 1, '9.0', 9, 90, 116, 1169, NOW() - INTERVAL 4155 SECOND, 444),
  (104, 1, 3, -193, 592, 0, 1, '8.7', 8, 87, 810, 8105, NOW() - INTERVAL 4110 SECOND, 446),
  (104, 1, 4, 341, 147, 0, 1, '9.5', 9, 95, 123, 1236, NOW() - INTERVAL 4065 SECOND, 921),
  (104, 1, 5, 280, -511, 0, 1, '9.7', 9, 97, 265, 2650, NOW() - INTERVAL 4020 SECOND, 725),
  (104, 1, 6, -7, -897, 0, 1, '8.7', 8, 87, 537, 5378, NOW() - INTERVAL 3975 SECOND, 703),
  (104, 1, 7, 573, 619, 0, 1, '9.7', 9, 97, 759, 7593, NOW() - INTERVAL 3930 SECOND, 372),
  (104, 1, 8, -17, -757, 0, 1, '9.2', 9, 92, 685, 6855, NOW() - INTERVAL 3885 SECOND, 638),
  (104, 1, 9, -258, 458, 1, 1, '10.7', 10, 107, 873, 8731, NOW() - INTERVAL 3840 SECOND, 737),
  (104, 1, 10, -285, 138, 0, 1, '9.3', 9, 93, 321, 3216, NOW() - INTERVAL 3795 SECOND, 334),
  (104, 1, 11, -76, 527, 1, 1, '10.7', 10, 107, 307, 3078, NOW() - INTERVAL 3750 SECOND, 130),
  (104, 1, 12, -508, -39, 0, 1, '8.9', 8, 89, 685, 6856, NOW() - INTERVAL 3705 SECOND, 693),
  (104, 1, 13, 632, -544, 0, 1, '9.7', 9, 97, 635, 6359, NOW() - INTERVAL 3660 SECOND, 308),
  (104, 1, 14, -69, 222, 0, 1, '10.3', 10, 103, 858, 8580, NOW() - INTERVAL 3615 SECOND, 311),
  (104, 1, 15, -313, -470, 0, 1, '9.9', 9, 99, 445, 4459, NOW() - INTERVAL 3570 SECOND, 621),
  (104, 1, 16, 440, -241, 1, 1, '10.5', 10, 105, 481, 4817, NOW() - INTERVAL 3525 SECOND, 452),
  (104, 1, 17, 483, -463, 1, 1, '10.9', 10, 109, 528, 5287, NOW() - INTERVAL 3480 SECOND, 812),
  (104, 1, 18, 730, 607, 0, 1, '9.0', 9, 90, 178, 1781, NOW() - INTERVAL 3435 SECOND, 290),
  (104, 1, 19, 155, 459, 0, 1, '9.3', 9, 93, 653, 6539, NOW() - INTERVAL 3390 SECOND, 343),
  (104, 1, 20, -709, 776, 0, 1, '9.1', 9, 91, 774, 7743, NOW() - INTERVAL 3345 SECOND, 688),
  (104, 1, 21, -265, -440, 0, 1, '9.1', 9, 91, 830, 8303, NOW() - INTERVAL 3300 SECOND, 150),
  (104, 1, 22, -850, -806, 0, 1, '9.9', 9, 99, 255, 2557, NOW() - INTERVAL 3255 SECOND, 625),
  (104, 1, 23, 840, 673, 0, 1, '8.6', 8, 86, 79, 797, NOW() - INTERVAL 3210 SECOND, 424),
  (104, 1, 24, 389, 278, 0, 1, '9.1', 9, 91, 204, 2046, NOW() - INTERVAL 3165 SECOND, 506),
  (104, 1, 25, -82, -401, 1, 1, '10.9', 10, 109, 156, 1560, NOW() - INTERVAL 3120 SECOND, 914),
  (104, 1, 26, 637, 862, 0, 1, '9.6', 9, 96, 793, 7931, NOW() - INTERVAL 3075 SECOND, 797),
  (104, 1, 27, -30, -452, 0, 1, '9.9', 9, 99, 185, 1858, NOW() - INTERVAL 3030 SECOND, 475),
  (104, 1, 28, -798, 241, 1, 1, '10.7', 10, 107, 260, 2601, NOW() - INTERVAL 2985 SECOND, 467),
  (104, 1, 29, -627, 741, 1, 1, '10.9', 10, 109, 480, 4808, NOW() - INTERVAL 2940 SECOND, 572),
  (104, 1, 30, 319, -251, 0, 1, '9.3', 9, 93, 778, 7787, NOW() - INTERVAL 2895 SECOND, 627);

INSERT INTO `Scheiben` (`ScheibenID`, `Starterliste`, `StarterlistenID`, `Startzeit`, `StartNr`,
  `Nachname`, `Vorname`, `Geschlecht`, `Land`, `SportpassID`, `StandNr`, `Disziplin`, `DisziplinID`,
  `Klasse`, `KlassenID`, `Verein`, `VereinsID`, `Mannschaft`, `MannschaftsID`, `Rangliste`, `RanglistenID`,
  `Gruppe`, `GruppenID`, `Status`, `Trefferzahl`, `TotalRing`, `TotalRing01`, `BesterTeiler01`, `Zeitstempel`)
VALUES (105, 'Sync-Test', 2, NOW() - INTERVAL 3120 SECOND, 105, 'Wagner', 'Lea', 'female', 'GER', 9000105,
  5, 'LG 10m 20 Schuss', 10110020, 'Damen', 1,
  'SV Testhausen', 7, 'SV Testhausen 1', 1, 'Vereinsmeisterschaft', 3,
  'Gruppe A', 1, 'S', 20, 190, 1971, 37, NOW() - INTERVAL 2040 SECOND);
INSERT INTO `Serien` (`ScheibenID`, `Stellung`, `Serie`, `Ring`, `Ring01`) VALUES
  (105, 1, 1, 96, 991),
  (105, 1, 2, 94, 980);
INSERT INTO `Treffer` (`ScheibenID`, `Stellung`, `Treffer`, `x`, `y`, `Innenzehner`, `Wertung`, `Text`, `Ring`, `Ring01`, `Teiler01`, `Teiler001`, `Zeitstempel`, `Millisekunden`) VALUES
  (105, 0, 1, -773, -477, 1, 1, '10.4', 10, 104, 857, 8576, NOW() - INTERVAL 3000 SECOND, 398),
  (105, 0, 2, 676, 296, 0, 1, '10.1', 10, 101, 717, 7170, NOW() - INTERVAL 2970 SECOND, 877),
  (105, 1, 1, 667, 279, 0, 1, '10.3', 10, 103, 394, 3947, NOW() - INTERVAL 2940 SECOND, 6),
  (105, 1, 2, -180, -289, 0, 1, '10.0', 10, 100, 776, 7766, NOW() - INTERVAL 2895 SECOND, 873),
  (105, 1, 3, 811, -42, 0, 1, '9.1', 9, 91, 556, 5568, NOW() - INTERVAL 2850 SECOND, 819),
  (105, 1, 4, 335, -449, 1, 1, '10.9', 10, 109, 504, 5043, NOW() - INTERVAL 2805 SECOND, 279),
  (105, 1, 5, -8, 94, 0, 1, '10.1', 10, 101, 34, 346, NOW() - INTERVAL 2760 SECOND, 344),
  (105, 1, 6, 469, 490, 0, 1, '10.0', 10, 100, 822, 8226, NOW() - INTERVAL 2715 SECOND, 741),
  (105, 1, 7, -562, 821, 0, 1, '9.4', 9, 94, 483, 4832, NOW() - INTERVAL 2670 SECOND, 637),
  (105, 1, 8, 193, -845, 0, 1, '9.3', 9, 93, 408, 4089, NOW() - INTERVAL 2625 SECOND, 577),
  (105, 1, 9, 457, -845, 1, 1, '10.6', 10, 106, 90, 906, NOW() - INTERVAL 2580 SECOND, 138),
  (105, 1, 10, 875, 45, 0, 1, '9.4', 9, 94, 191, 1910, NOW() - INTERVAL 2535 SECOND, 266),
  (105, 1, 11, -124, -230, 0, 1, '10.2', 10, 102, 221, 2217, NOW() - INTERVAL 2490 SECOND, 334),
  (105, 1, 12, -209, 658, 0, 1, '10.1', 10, 101, 393, 3934, NOW() - INTERVAL 2445 SECOND, 770),
  (105, 1, 13, 803, -37, 1, 1, '10.6', 10, 106, 263, 2631, NOW() - INTERVAL 2400 SECOND, 481),
  (105, 1, 14, -861, 634, 0, 1, '9.3', 9, 93, 557, 5570, NOW() - INTERVAL 2355 SECOND, 974),
  (105, 1, 15, -184, -441, 0, 1, '9.4', 9, 94, 670, 6701, NOW() - INTERVAL 2310 SECOND, 799),
  (105, 1, 16, 434, -818, 0, 1, '10.0', 10, 100, 777, 7770, NOW() - INTERVAL 2265 SECOND, 972),
  (105, 1, 17, -394, -492, 0, 1, '8.8', 8, 88, 864, 8640, NOW() - INTERVAL 2220 SECOND, 636),
  (105, 1, 18, -588, -412, 1, 1, '10.8', 10, 108, 134, 1347, NOW() - INTERVAL 2175 SECOND, 685),
  (105, 1, 19, -666, 255, 0, 1, '9.5', 9, 95, 228, 2287, NOW() - INTERVAL 2130 SECOND, 716),
  (105, 1, 20, -376, 670, 0, 1, '9.3', 9, 93, 382, 3822, NOW() - INTERVAL 2085 SECOND, 620);

INSERT INTO `Scheiben` (`ScheibenID`, `Starterliste`, `StarterlistenID`, `Startzeit`, `StartNr`,
  `Nachname`, `Vorname`, `Geschlecht`, `Land`, `SportpassID`, `StandNr`, `Disziplin`, `DisziplinID`,
  `Klasse`, `KlassenID`, `Verein`, `VereinsID`, `Mannschaft`, `MannschaftsID`, `Rangliste`, `RanglistenID`,
  `Gruppe`, `GruppenID`, `Status`, `Trefferzahl`, `TotalRing`, `TotalRing01`, `BesterTeiler01`, `Zeitstempel`)
VALUES (106, 'Sync-Test', 2, NOW() - INTERVAL 2520 SECOND, 106, 'Becker', 'Felix', 'male', 'GER', 9000106,
  6, 'LP 10m 20 Schuss', 20110020, 'Herren', 2,
  'SV Testhausen', 7, 'SV Testhausen 2', 2, 'Vereinsmeisterschaft', 3,
  'Gruppe B', 2, 'S', 20, 186, 1984, 11, NOW() - INTERVAL 1500 SECOND);
INSERT INTO `Serien` (`ScheibenID`, `Stellung`, `Serie`, `Ring`, `Ring01`) VALUES
  (106, 1, 1, 91, 971),
  (106, 1, 2, 95, 1013);
INSERT INTO `Treffer` (`ScheibenID`, `Stellung`, `Treffer`, `x`, `y`, `Innenzehner`, `Wertung`, `Text`, `Ring`, `Ring01`, `Teiler01`, `Teiler001`, `Zeitstempel`, `Millisekunden`) VALUES
  (106, 1, 1, 839, -40, 1, 1, '10.5', 10, 105, 847, 8477, NOW() - INTERVAL 2400 SECOND, 108),
  (106, 1, 2, -13, -159, 1, 1, '10.9', 10, 109, 655, 6557, NOW() - INTERVAL 2355 SECOND, 724),
  (106, 1, 3, -587, -9, 1, 1, '10.8', 10, 108, 185, 1858, NOW() - INTERVAL 2310 SECOND, 988),
  (106, 1, 4, 432, -347, 0, 1, '8.9', 8, 89, 635, 6358, NOW() - INTERVAL 2265 SECOND, 793),
  (106, 1, 5, 90, 52, 0, 1, '9.1', 9, 91, 451, 4519, NOW() - INTERVAL 2220 SECOND, 274),
  (106, 1, 6, -240, 844, 0, 1, '9.5', 9, 95, 256, 2561, NOW() - INTERVAL 2175 SECOND, 285),
  (106, 1, 7, 23, -401, 0, 1, '8.9', 8, 89, 773, 7737, NOW() - INTERVAL 2130 SECOND, 583),
  (106, 1, 8, 349, 468, 1, 1, '10.4', 10, 104, 393, 3935, NOW() - INTERVAL 2085 SECOND, 29),
  (106, 1, 9, 112, 842, 0, 1, '8.6', 8, 86, 337, 3372, NOW() - INTERVAL 2040 SECOND, 499),
  (106, 1, 10, -466, -174, 0, 1, '9.5', 9, 95, 821, 8214, NOW() - INTERVAL 1995 SECOND, 348),
  (106, 1, 11, -328, 320, 1, 1, '10.4', 10, 104, 723, 7234, NOW() - INTERVAL 1950 SECOND, 569),
  (106, 1, 12, -880, 158, 1, 1, '10.7', 10, 107, 200, 2001, NOW() - INTERVAL 1905 SECOND, 247),
  (106, 1, 13, 574, -68, 0, 1, '9.8', 9, 98, 505, 5058, NOW() - INTERVAL 1860 SECOND, 776),
  (106, 1, 14, -408, 514, 0, 1, '9.8', 9, 98, 492, 4927, NOW() - INTERVAL 1815 SECOND, 458),
  (106, 1, 15, 723, -865, 1, 1, '10.8', 10, 108, 100, 1004, NOW() - INTERVAL 1770 SECOND, 226),
  (106, 1, 16, -72, 516, 0, 1, '9.2', 9, 92, 254, 2544, NOW() - INTERVAL 1725 SECOND, 679),
  (106, 1, 17, 291, -145, 0, 1, '8.8', 8, 88, 489, 4898, NOW() - INTERVAL 1680 SECOND, 543),
  (106, 1, 18, -196, -29, 1, 1, '10.4', 10, 104, 768, 7688, NOW() - INTERVAL 1635 SECOND, 338),
  (106, 1, 19, -180, 539, 1, 1, '10.8', 10, 108, 469, 4694, NOW() - INTERVAL 1590 SECOND, 313),
  (106, 1, 20, -386, -428, 1, 1, '10.6', 10, 106, 128, 1283, NOW() - INTERVAL 1545 SECOND, 323);

-- Heute, laeuft noch: letzter Treffer und Zeitstempel = jetzt -> Ruhezeit
INSERT INTO `Scheiben` (`ScheibenID`, `Starterliste`, `StarterlistenID`, `Startzeit`, `StartNr`,
  `Nachname`, `Vorname`, `Geschlecht`, `Land`, `SportpassID`, `StandNr`, `Disziplin`, `DisziplinID`,
  `Klasse`, `KlassenID`, `Verein`, `VereinsID`, `Mannschaft`, `MannschaftsID`, `Rangliste`, `RanglistenID`,
  `Gruppe`, `GruppenID`, `Status`, `Trefferzahl`, `TotalRing`, `TotalRing01`, `BesterTeiler01`, `Zeitstempel`)
VALUES (107, 'Sync-Test', 2, NOW() - INTERVAL 600 SECOND, 107, 'Hoffmann', 'Mia', 'female', 'GER', 9000107,
  7, 'KK 50m liegend 30 Schuss', 40180030, 'Damen', 1,
  'SV Testhausen', 7, 'SV Testhausen 1', 1, 'Vereinsmeisterschaft', 3,
  'Gruppe A', 1, 'S', 30, 277, 2913, 11, NOW() - INTERVAL 0 SECOND);
INSERT INTO `Serien` (`ScheibenID`, `Stellung`, `Serie`, `Ring`, `Ring01`) VALUES
  (107, 1, 1, 94, 988),
  (107, 1, 2, 93, 981),
  (107, 1, 3, 90, 944);
INSERT INTO `Treffer` (`ScheibenID`, `Stellung`, `Treffer`, `x`, `y`, `Innenzehner`, `Wertung`, `Text`, `Ring`, `Ring01`, `Teiler01`, `Teiler001`, `Zeitstempel`, `Millisekunden`) VALUES
  (107, 1, 1, -278, -726, 0, 1, '8.9', 8, 89, 259, 2591, NOW() - INTERVAL 480 SECOND, 571),
  (107, 1, 2, 665, -48, 1, 1, '10.9', 10, 109, 625, 6259, NOW() - INTERVAL 480 SECOND, 809),
  (107, 1, 3, 366, -438, 0, 1, '10.3', 10, 103, 799, 7998, NOW() - INTERVAL 480 SECOND, 389),
  (107, 1, 4, 22, 6, 1, 1, '10.8', 10, 108, 309, 3099, NOW() - INTERVAL 480 SECOND, 439),
  (107, 1, 5, -275, 264, 0, 1, '9.1', 9, 91, 640, 6400, NOW() - INTERVAL 480 SECOND, 624),
  (107, 1, 6, 615, -697, 0, 1, '9.2', 9, 92, 786, 7863, NOW() - INTERVAL 480 SECOND, 640),
  (107, 1, 7, -468, -359, 0, 1, '9.2', 9, 92, 681, 6811, NOW() - INTERVAL 480 SECOND, 160),
  (107, 1, 8, -409, -545, 1, 1, '10.9', 10, 109, 570, 5701, NOW() - INTERVAL 480 SECOND, 160),
  (107, 1, 9, -895, -64, 0, 1, '10.1', 10, 101, 466, 4669, NOW() - INTERVAL 480 SECOND, 481),
  (107, 1, 10, -304, -834, 0, 1, '9.4', 9, 94, 242, 2424, NOW() - INTERVAL 480 SECOND, 723),
  (107, 1, 11, -321, 539, 1, 1, '10.9', 10, 109, 885, 8857, NOW() - INTERVAL 480 SECOND, 72),
  (107, 1, 12, 507, -422, 1, 1, '10.4', 10, 104, 275, 2759, NOW() - INTERVAL 480 SECOND, 677),
  (107, 1, 13, 746, -495, 0, 1, '10.2', 10, 102, 440, 4401, NOW() - INTERVAL 480 SECOND, 557),
  (107, 1, 14, -440, 426, 1, 1, '10.5', 10, 105, 157, 1574, NOW() - INTERVAL 480 SECOND, 846),
  (107, 1, 15, -609, -754, 0, 1, '9.5', 9, 95, 66, 662, NOW() - INTERVAL 480 SECOND, 811),
  (107, 1, 16, -271, 318, 0, 1, '8.9', 8, 89, 771, 7719, NOW() - INTERVAL 480 SECOND, 943),
  (107, 1, 17, -309, -1, 0, 1, '9.2', 9, 92, 132, 1327, NOW() - INTERVAL 480 SECOND, 705),
  (107, 1, 18, -278, 533, 0, 1, '9.5', 9, 95, 417, 4174, NOW() - INTERVAL 480 SECOND, 512),
  (107, 1, 19, 205, 111, 0, 1, '9.3', 9, 93, 453, 4531, NOW() - INTERVAL 480 SECOND, 612),
  (107, 1, 20, -819, -16, 0, 1, '9.7', 9, 97, 757, 7575, NOW() - INTERVAL 480 SECOND, 618),
  (107, 1, 21, -388, -848, 0, 1, '9.1', 9, 91, 98, 983, NOW() - INTERVAL 480 SECOND, 984),
  (107, 1, 22, 480, 812, 0, 1, '9.5', 9, 95, 886, 8869, NOW() - INTERVAL 480 SECOND, 601),
  (107, 1, 23, -858, 666, 0, 1, '8.6', 8, 86, 693, 6934, NOW() - INTERVAL 480 SECOND, 590),
  (107, 1, 24, -818, 662, 1, 1, '10.8', 10, 108, 779, 7792, NOW() - INTERVAL 480 SECOND, 481),
  (107, 1, 25, 162, 434, 0, 1, '10.3', 10, 103, 457, 4574, NOW() - INTERVAL 480 SECOND, 185),
  (107, 1, 26, 298, -8, 0, 1, '9.0', 9, 90, 655, 6557, NOW() - INTERVAL 480 SECOND, 992),
  (107, 1, 27, -714, 62, 0, 1, '9.4', 9, 94, 361, 3616, NOW() - INTERVAL 480 SECOND, 341),
  (107, 1, 28, -243, 472, 0, 1, '8.7', 8, 87, 112, 1122, NOW() - INTERVAL 480 SECOND, 337),
  (107, 1, 29, -57, 520, 0, 1, '8.7', 8, 87, 512, 5124, NOW() - INTERVAL 480 SECOND, 678),
  (107, 1, 30, -80, 766, 0, 1, '10.3', 10, 103, 783, 7838, NOW() - INTERVAL 0 SECOND, 37);

-- Heute, ohne Zeitstempel: Tag kommt aus der Startzeit
INSERT INTO `Scheiben` (`ScheibenID`, `Starterliste`, `StarterlistenID`, `Startzeit`, `StartNr`,
  `Nachname`, `Vorname`, `Geschlecht`, `Land`, `SportpassID`, `StandNr`, `Disziplin`, `DisziplinID`,
  `Klasse`, `KlassenID`, `Verein`, `VereinsID`, `Mannschaft`, `MannschaftsID`, `Rangliste`, `RanglistenID`,
  `Gruppe`, `GruppenID`, `Status`, `Trefferzahl`, `TotalRing`, `TotalRing01`, `BesterTeiler01`, `Zeitstempel`)
VALUES (108, 'Sync-Test', 2, NOW() - INTERVAL 1920 SECOND, 108, 'Schulz', 'Paul', 'male', 'GER', 9000108,
  8, 'LG 10m Auflage 30 Schuss', 10410030, 'Herren', 2,
  'SV Testhausen', 7, 'SV Testhausen 2', 2, 'Vereinsmeisterschaft', 3,
  'Gruppe B', 2, 'S', 30, 279, 2918, 12, NULL);
INSERT INTO `Serien` (`ScheibenID`, `Stellung`, `Serie`, `Ring`, `Ring01`) VALUES
  (108, 1, 1, 90, 956),
  (108, 1, 2, 95, 992),
  (108, 1, 3, 94, 970);
INSERT INTO `Treffer` (`ScheibenID`, `Stellung`, `Treffer`, `x`, `y`, `Innenzehner`, `Wertung`, `Text`, `Ring`, `Ring01`, `Teiler01`, `Teiler001`, `Zeitstempel`, `Millisekunden`) VALUES
  (108, 1, 1, 228, -604, 0, 1, '10.0', 10, 100, 397, 3973, NOW() - INTERVAL 1800 SECOND, 943),
  (108, 1, 2, 327, 140, 0, 1, '8.8', 8, 88, 769, 7692, NOW() - INTERVAL 1755 SECOND, 884),
  (108, 1, 3, -758, -335, 0, 1, '9.6', 9, 96, 796, 7966, NOW() - INTERVAL 1710 SECOND, 348),
  (108, 1, 4, 713, 139, 0, 1, '9.4', 9, 94, 278, 2780, NOW() - INTERVAL 1665 SECOND, 289),
  (108, 1, 5, 586, -289, 0, 1, '9.6', 9, 96, 862, 8629, NOW() - INTERVAL 1620 SECOND, 593),
  (108, 1, 6, 451, 102, 0, 1, '8.9', 8, 89, 891, 8912, NOW() - INTERVAL 1575 SECOND, 457),
  (108, 1, 7, 203, 91, 0, 1, '9.8', 9, 98, 358, 3585, NOW() - INTERVAL 1530 SECOND, 565),
  (108, 1, 8, 662, 212, 0, 1, '10.2', 10, 102, 391, 3917, NOW() - INTERVAL 1485 SECOND, 955),
  (108, 1, 9, -241, 880, 0, 1, '8.6', 8, 86, 198, 1983, NOW() - INTERVAL 1440 SECOND, 585),
  (108, 1, 10, -116, -422, 1, 1, '10.7', 10, 107, 881, 8816, NOW() - INTERVAL 1395 SECOND, 44),
  (108, 1, 11, -249, 625, 0, 1, '10.3', 10, 103, 489, 4896, NOW() - INTERVAL 1350 SECOND, 395),
  (108, 1, 12, 459, 722, 0, 1, '10.0', 10, 100, 845, 8452, NOW() - INTERVAL 1305 SECOND, 507),
  (108, 1, 13, -825, -642, 0, 1, '9.9', 9, 99, 519, 5199, NOW() - INTERVAL 1260 SECOND, 339),
  (108, 1, 14, 881, -695, 0, 1, '8.7', 8, 87, 900, 9007, NOW() - INTERVAL 1215 SECOND, 102),
  (108, 1, 15, 177, 35, 0, 1, '9.2', 9, 92, 20, 202, NOW() - INTERVAL 1170 SECOND, 419),
  (108, 1, 16, 883, 440, 0, 1, '10.2', 10, 102, 163, 1631, NOW() - INTERVAL 1125 SECOND, 480),
  (108, 1, 17, 700, -358, 0, 1, '9.7', 9, 97, 351, 3519, NOW() - INTERVAL 1080 SECOND, 709),
  (108, 1, 18, -86, 430, 1, 1, '10.5', 10, 105, 87, 875, NOW() - INTERVAL 1035 SECOND, 872),
  (108, 1, 19, 481, 859, 0, 1, '10.1', 10, 101, 551, 5516, NOW() - INTERVAL 990 SECOND, 977),
  (108, 1, 20, -252, 383, 1, 1, '10.6', 10, 106, 740, 7407, NOW() - INTERVAL 945 SECOND, 893),
  (108, 1, 21, 208, -827, 0, 1, '10.0', 10, 100, 637, 6371, NOW() - INTERVAL 900 SECOND, 240),
  (108, 1, 22, 392, 501, 0, 1, '8.7', 8, 87, 299, 2993, NOW() - INTERVAL 855 SECOND, 764),
  (108, 1, 23, -715, -12, 0, 1, '9.2', 9, 92, 105, 1051, NOW() - INTERVAL 810 SECOND, 454),
  (108, 1, 24, -560, 521, 0, 1, '9.4', 9, 94, 311, 3110, NOW() - INTERVAL 765 SECOND, 47),
  (108, 1, 25, -236, 730, 0, 1, '10.3', 10, 103, 62, 624, NOW() - INTERVAL 720 SECOND, 367),
  (108, 1, 26, -133, -18, 0, 1, '9.0', 9, 90, 154, 1543, NOW() - INTERVAL 675 SECOND, 543),
  (108, 1, 27, -57, 259, 0, 1, '9.5', 9, 95, 703, 7032, NOW() - INTERVAL 630 SECOND, 174),
  (108, 1, 28, -542, -739, 0, 1, '10.0', 10, 100, 629, 6296, NOW() - INTERVAL 585 SECOND, 634),
  (108, 1, 29, 499, -407, 1, 1, '10.8', 10, 108, 514, 5149, NOW() - INTERVAL 540 SECOND, 146),
  (108, 1, 30, -425, 44, 0, 1, '10.1', 10, 101, 658, 6584, NOW() - INTERVAL 495 SECOND, 470);

-- Gestern
INSERT INTO `Scheiben` (`ScheibenID`, `Starterliste`, `StarterlistenID`, `Startzeit`, `StartNr`,
  `Nachname`, `Vorname`, `Geschlecht`, `Land`, `SportpassID`, `StandNr`, `Disziplin`, `DisziplinID`,
  `Klasse`, `KlassenID`, `Verein`, `VereinsID`, `Mannschaft`, `MannschaftsID`, `Rangliste`, `RanglistenID`,
  `Gruppe`, `GruppenID`, `Status`, `Trefferzahl`, `TotalRing`, `TotalRing01`, `BesterTeiler01`, `Zeitstempel`)
VALUES (201, 'Sync-Test', 2, TIMESTAMP(CURDATE() - INTERVAL 1 DAY, '18:00:00') - INTERVAL 7320 SECOND, 201, 'Koch', 'Emma', 'female', 'GER', 9000201,
  1, 'LG 10m 20 Schuss', 10110020, 'Damen', 1,
  'SV Testhausen', 7, 'SV Testhausen 1', 1, 'Vereinsmeisterschaft', 3,
  'Gruppe A', 1, 'S', 20, 187, 1961, 9, TIMESTAMP(CURDATE() - INTERVAL 1 DAY, '18:00:00') - INTERVAL 6300 SECOND);
INSERT INTO `Serien` (`ScheibenID`, `Stellung`, `Serie`, `Ring`, `Ring01`) VALUES
  (201, 1, 1, 93, 971),
  (201, 1, 2, 94, 990);
INSERT INTO `Treffer` (`ScheibenID`, `Stellung`, `Treffer`, `x`, `y`, `Innenzehner`, `Wertung`, `Text`, `Ring`, `Ring01`, `Teiler01`, `Teiler001`, `Zeitstempel`, `Millisekunden`) VALUES
  (201, 1, 1, 341, 626, 0, 1, '9.4', 9, 94, 513, 5134, TIMESTAMP(CURDATE() - INTERVAL 1 DAY, '18:00:00') - INTERVAL 7200 SECOND, 794),
  (201, 1, 2, 736, -429, 1, 1, '10.7', 10, 107, 626, 6265, TIMESTAMP(CURDATE() - INTERVAL 1 DAY, '18:00:00') - INTERVAL 7155 SECOND, 224),
  (201, 1, 3, 403, -511, 0, 1, '8.6', 8, 86, 640, 6404, TIMESTAMP(CURDATE() - INTERVAL 1 DAY, '18:00:00') - INTERVAL 7110 SECOND, 694),
  (201, 1, 4, 647, 576, 0, 1, '10.0', 10, 100, 790, 7902, TIMESTAMP(CURDATE() - INTERVAL 1 DAY, '18:00:00') - INTERVAL 7065 SECOND, 643),
  (201, 1, 5, -702, 385, 0, 1, '9.5', 9, 95, 666, 6660, TIMESTAMP(CURDATE() - INTERVAL 1 DAY, '18:00:00') - INTERVAL 7020 SECOND, 316),
  (201, 1, 6, 715, 2, 1, 1, '10.7', 10, 107, 39, 399, TIMESTAMP(CURDATE() - INTERVAL 1 DAY, '18:00:00') - INTERVAL 6975 SECOND, 373),
  (201, 1, 7, 599, -631, 0, 1, '10.3', 10, 103, 97, 974, TIMESTAMP(CURDATE() - INTERVAL 1 DAY, '18:00:00') - INTERVAL 6930 SECOND, 334),
  (201, 1, 8, 630, -50, 0, 1, '9.1', 9, 91, 184, 1843, TIMESTAMP(CURDATE() - INTERVAL 1 DAY, '18:00:00') - INTERVAL 6885 SECOND, 135),
  (201, 1, 9, 710, 204, 0, 1, '8.8', 8, 88, 379, 3798, TIMESTAMP(CURDATE() - INTERVAL 1 DAY, '18:00:00') - INTERVAL 6840 SECOND, 513),
  (201, 1, 10, -342, 800, 0, 1, '10.0', 10, 100, 173, 1734, TIMESTAMP(CURDATE() - INTERVAL 1 DAY, '18:00:00') - INTERVAL 6795 SECOND, 935),
  (201, 1, 11, 788, 86, 0, 1, '9.7', 9, 97, 830, 8304, TIMESTAMP(CURDATE() - INTERVAL 1 DAY, '18:00:00') - INTERVAL 6750 SECOND, 764),
  (201, 1, 12, 882, -207, 1, 1, '10.4', 10, 104, 828, 8281, TIMESTAMP(CURDATE() - INTERVAL 1 DAY, '18:00:00') - INTERVAL 6705 SECOND, 479),
  (201, 1, 13, -746, -612, 0, 1, '9.5', 9, 95, 777, 7773, TIMESTAMP(CURDATE() - INTERVAL 1 DAY, '18:00:00') - INTERVAL 6660 SECOND, 880),
  (201, 1, 14, 485, 583, 1, 1, '10.6', 10, 106, 695, 6956, TIMESTAMP(CURDATE() - INTERVAL 1 DAY, '18:00:00') - INTERVAL 6615 SECOND, 990),
  (201, 1, 15, 832, 747, 0, 1, '9.9', 9, 99, 575, 5755, TIMESTAMP(CURDATE() - INTERVAL 1 DAY, '18:00:00') - INTERVAL 6570 SECOND, 92),
  (201, 1, 16, 719, -92, 1, 1, '10.8', 10, 108, 19, 194, TIMESTAMP(CURDATE() - INTERVAL 1 DAY, '18:00:00') - INTERVAL 6525 SECOND, 549),
  (201, 1, 17, -647, 31, 0, 1, '9.4', 9, 94, 382, 3824, TIMESTAMP(CURDATE() - INTERVAL 1 DAY, '18:00:00') - INTERVAL 6480 SECOND, 598),
  (201, 1, 18, -120, 784, 0, 1, '10.0', 10, 100, 658, 6585, TIMESTAMP(CURDATE() - INTERVAL 1 DAY, '18:00:00') - INTERVAL 6435 SECOND, 110),
  (201, 1, 19, 482, -422, 0, 1, '9.5', 9, 95, 487, 4870, TIMESTAMP(CURDATE() - INTERVAL 1 DAY, '18:00:00') - INTERVAL 6390 SECOND, 634),
  (201, 1, 20, 249, -229, 0, 1, '9.2', 9, 92, 629, 6293, TIMESTAMP(CURDATE() - INTERVAL 1 DAY, '18:00:00') - INTERVAL 6345 SECOND, 663);

INSERT INTO `Scheiben` (`ScheibenID`, `Starterliste`, `StarterlistenID`, `Startzeit`, `StartNr`,
  `Nachname`, `Vorname`, `Geschlecht`, `Land`, `SportpassID`, `StandNr`, `Disziplin`, `DisziplinID`,
  `Klasse`, `KlassenID`, `Verein`, `VereinsID`, `Mannschaft`, `MannschaftsID`, `Rangliste`, `RanglistenID`,
  `Gruppe`, `GruppenID`, `Status`, `Trefferzahl`, `TotalRing`, `TotalRing01`, `BesterTeiler01`, `Zeitstempel`)
VALUES (202, 'Sync-Test', 2, TIMESTAMP(CURDATE() - INTERVAL 1 DAY, '18:00:00') - INTERVAL 5520 SECOND, 202, 'Richter', 'Ben', 'male', 'GER', 9000202,
  2, 'LP 10m 20 Schuss', 20110020, 'Herren', 2,
  'SV Testhausen', 7, 'SV Testhausen 2', 2, 'Vereinsmeisterschaft', 3,
  'Gruppe B', 2, 'S', 20, 182, 1932, 21, TIMESTAMP(CURDATE() - INTERVAL 1 DAY, '18:00:00') - INTERVAL 4440 SECOND);
INSERT INTO `Serien` (`ScheibenID`, `Stellung`, `Serie`, `Ring`, `Ring01`) VALUES
  (202, 1, 1, 90, 957),
  (202, 1, 2, 92, 975);
INSERT INTO `Treffer` (`ScheibenID`, `Stellung`, `Treffer`, `x`, `y`, `Innenzehner`, `Wertung`, `Text`, `Ring`, `Ring01`, `Teiler01`, `Teiler001`, `Zeitstempel`, `Millisekunden`) VALUES
  (202, 0, 1, -417, 851, 0, 1, '9.0', 9, 90, 376, 3761, TIMESTAMP(CURDATE() - INTERVAL 1 DAY, '18:00:00') - INTERVAL 5400 SECOND, 702),
  (202, 0, 2, -148, 215, 0, 1, '10.2', 10, 102, 665, 6655, TIMESTAMP(CURDATE() - INTERVAL 1 DAY, '18:00:00') - INTERVAL 5370 SECOND, 62),
  (202, 1, 1, -85, -335, 1, 1, '10.8', 10, 108, 199, 1991, TIMESTAMP(CURDATE() - INTERVAL 1 DAY, '18:00:00') - INTERVAL 5340 SECOND, 971),
  (202, 1, 2, 836, 787, 0, 1, '9.5', 9, 95, 470, 4701, TIMESTAMP(CURDATE() - INTERVAL 1 DAY, '18:00:00') - INTERVAL 5295 SECOND, 678),
  (202, 1, 3, -466, 414, 1, 1, '10.6', 10, 106, 659, 6599, TIMESTAMP(CURDATE() - INTERVAL 1 DAY, '18:00:00') - INTERVAL 5250 SECOND, 994),
  (202, 1, 4, -857, -797, 0, 1, '9.9', 9, 99, 810, 8105, TIMESTAMP(CURDATE() - INTERVAL 1 DAY, '18:00:00') - INTERVAL 5205 SECOND, 249),
  (202, 1, 5, -643, 711, 0, 1, '8.9', 8, 89, 583, 5833, TIMESTAMP(CURDATE() - INTERVAL 1 DAY, '18:00:00') - INTERVAL 5160 SECOND, 70),
  (202, 1, 6, 799, 667, 0, 1, '9.0', 9, 90, 572, 5723, TIMESTAMP(CURDATE() - INTERVAL 1 DAY, '18:00:00') - INTERVAL 5115 SECOND, 600),
  (202, 1, 7, -458, 765, 0, 1, '8.7', 8, 87, 895, 8953, TIMESTAMP(CURDATE() - INTERVAL 1 DAY, '18:00:00') - INTERVAL 5070 SECOND, 336),
  (202, 1, 8, 685, -598, 0, 1, '8.7', 8, 87, 812, 8129, TIMESTAMP(CURDATE() - INTERVAL 1 DAY, '18:00:00') - INTERVAL 5025 SECOND, 2),
  (202, 1, 9, -333, 858, 0, 1, '9.5', 9, 95, 153, 1532, TIMESTAMP(CURDATE() - INTERVAL 1 DAY, '18:00:00') - INTERVAL 4980 SECOND, 553),
  (202, 1, 10, -387, 735, 0, 1, '10.1', 10, 101, 183, 1831, TIMESTAMP(CURDATE() - INTERVAL 1 DAY, '18:00:00') - INTERVAL 4935 SECOND, 676),
  (202, 1, 11, 874, -848, 0, 1, '8.9', 8, 89, 139, 1390, TIMESTAMP(CURDATE() - INTERVAL 1 DAY, '18:00:00') - INTERVAL 4890 SECOND, 366),
  (202, 1, 12, 717, 714, 0, 1, '8.9', 8, 89, 248, 2489, TIMESTAMP(CURDATE() - INTERVAL 1 DAY, '18:00:00') - INTERVAL 4845 SECOND, 331),
  (202, 1, 13, -868, -544, 0, 1, '9.3', 9, 93, 276, 2760, TIMESTAMP(CURDATE() - INTERVAL 1 DAY, '18:00:00') - INTERVAL 4800 SECOND, 129),
  (202, 1, 14, 619, -38, 0, 1, '10.3', 10, 103, 543, 5431, TIMESTAMP(CURDATE() - INTERVAL 1 DAY, '18:00:00') - INTERVAL 4755 SECOND, 763),
  (202, 1, 15, -770, 75, 0, 1, '9.0', 9, 90, 464, 4645, TIMESTAMP(CURDATE() - INTERVAL 1 DAY, '18:00:00') - INTERVAL 4710 SECOND, 525),
  (202, 1, 16, 315, -677, 0, 1, '9.8', 9, 98, 467, 4678, TIMESTAMP(CURDATE() - INTERVAL 1 DAY, '18:00:00') - INTERVAL 4665 SECOND, 226),
  (202, 1, 17, 359, -812, 0, 1, '10.0', 10, 100, 749, 7498, TIMESTAMP(CURDATE() - INTERVAL 1 DAY, '18:00:00') - INTERVAL 4620 SECOND, 308),
  (202, 1, 18, 38, 417, 0, 1, '9.7', 9, 97, 36, 360, TIMESTAMP(CURDATE() - INTERVAL 1 DAY, '18:00:00') - INTERVAL 4575 SECOND, 490),
  (202, 1, 19, 835, -78, 1, 1, '10.7', 10, 107, 441, 4411, TIMESTAMP(CURDATE() - INTERVAL 1 DAY, '18:00:00') - INTERVAL 4530 SECOND, 502),
  (202, 1, 20, 558, 8, 1, 1, '10.9', 10, 109, 80, 801, TIMESTAMP(CURDATE() - INTERVAL 1 DAY, '18:00:00') - INTERVAL 4485 SECOND, 329);

INSERT INTO `Scheiben` (`ScheibenID`, `Starterliste`, `StarterlistenID`, `Startzeit`, `StartNr`,
  `Nachname`, `Vorname`, `Geschlecht`, `Land`, `SportpassID`, `StandNr`, `Disziplin`, `DisziplinID`,
  `Klasse`, `KlassenID`, `Verein`, `VereinsID`, `Mannschaft`, `MannschaftsID`, `Rangliste`, `RanglistenID`,
  `Gruppe`, `GruppenID`, `Status`, `Trefferzahl`, `TotalRing`, `TotalRing01`, `BesterTeiler01`, `Zeitstempel`)
VALUES (203, 'Sync-Test', 2, TIMESTAMP(CURDATE() - INTERVAL 1 DAY, '18:00:00') - INTERVAL 3720 SECOND, 203, 'Klein', 'Laura', 'female', 'GER', 9000203,
  3, 'KK 50m liegend 30 Schuss', 40180030, 'Damen', 1,
  'SV Testhausen', 7, 'SV Testhausen 1', 1, 'Vereinsmeisterschaft', 3,
  'Gruppe A', 1, 'S', 30, 284, 2989, 35, TIMESTAMP(CURDATE() - INTERVAL 1 DAY, '18:00:00') - INTERVAL 2250 SECOND);
INSERT INTO `Serien` (`ScheibenID`, `Stellung`, `Serie`, `Ring`, `Ring01`) VALUES
  (203, 1, 1, 95, 993),
  (203, 1, 2, 94, 991),
  (203, 1, 3, 95, 1005);
INSERT INTO `Treffer` (`ScheibenID`, `Stellung`, `Treffer`, `x`, `y`, `Innenzehner`, `Wertung`, `Text`, `Ring`, `Ring01`, `Teiler01`, `Teiler001`, `Zeitstempel`, `Millisekunden`) VALUES
  (203, 1, 1, 250, -225, 1, 1, '10.5', 10, 105, 691, 6911, TIMESTAMP(CURDATE() - INTERVAL 1 DAY, '18:00:00') - INTERVAL 3600 SECOND, 420),
  (203, 1, 2, -176, 889, 0, 1, '9.0', 9, 90, 686, 6866, TIMESTAMP(CURDATE() - INTERVAL 1 DAY, '18:00:00') - INTERVAL 3555 SECOND, 888),
  (203, 1, 3, 576, -795, 0, 1, '8.8', 8, 88, 299, 2999, TIMESTAMP(CURDATE() - INTERVAL 1 DAY, '18:00:00') - INTERVAL 3510 SECOND, 319),
  (203, 1, 4, -180, -688, 0, 1, '9.0', 9, 90, 596, 5968, TIMESTAMP(CURDATE() - INTERVAL 1 DAY, '18:00:00') - INTERVAL 3465 SECOND, 217),
  (203, 1, 5, -584, 444, 0, 1, '9.4', 9, 94, 498, 4983, TIMESTAMP(CURDATE() - INTERVAL 1 DAY, '18:00:00') - INTERVAL 3420 SECOND, 867),
  (203, 1, 6, -679, -183, 1, 1, '10.5', 10, 105, 870, 8708, TIMESTAMP(CURDATE() - INTERVAL 1 DAY, '18:00:00') - INTERVAL 3375 SECOND, 376),
  (203, 1, 7, -665, 661, 1, 1, '10.6', 10, 106, 290, 2909, TIMESTAMP(CURDATE() - INTERVAL 1 DAY, '18:00:00') - INTERVAL 3330 SECOND, 231),
  (203, 1, 8, 753, -22, 1, 1, '10.4', 10, 104, 870, 8708, TIMESTAMP(CURDATE() - INTERVAL 1 DAY, '18:00:00') - INTERVAL 3285 SECOND, 997),
  (203, 1, 9, 671, 776, 0, 1, '10.3', 10, 103, 641, 6419, TIMESTAMP(CURDATE() - INTERVAL 1 DAY, '18:00:00') - INTERVAL 3240 SECOND, 691),
  (203, 1, 10, 416, 240, 1, 1, '10.8', 10, 108, 31, 319, TIMESTAMP(CURDATE() - INTERVAL 1 DAY, '18:00:00') - INTERVAL 3195 SECOND, 951),
  (203, 1, 11, 447, 798, 0, 1, '9.6', 9, 96, 715, 7154, TIMESTAMP(CURDATE() - INTERVAL 1 DAY, '18:00:00') - INTERVAL 3150 SECOND, 29),
  (203, 1, 12, -531, -341, 0, 1, '9.8', 9, 98, 724, 7244, TIMESTAMP(CURDATE() - INTERVAL 1 DAY, '18:00:00') - INTERVAL 3105 SECOND, 943),
  (203, 1, 13, -205, -182, 1, 1, '10.5', 10, 105, 11, 112, TIMESTAMP(CURDATE() - INTERVAL 1 DAY, '18:00:00') - INTERVAL 3060 SECOND, 890),
  (203, 1, 14, -607, 259, 0, 1, '10.2', 10, 102, 678, 6786, TIMESTAMP(CURDATE() - INTERVAL 1 DAY, '18:00:00') - INTERVAL 3015 SECOND, 71),
  (203, 1, 15, -610, 617, 0, 1, '9.5', 9, 95, 653, 6530, TIMESTAMP(CURDATE() - INTERVAL 1 DAY, '18:00:00') - INTERVAL 2970 SECOND, 93),
  (203, 1, 16, 628, 186, 0, 1, '10.0', 10, 100, 225, 2256, TIMESTAMP(CURDATE() - INTERVAL 1 DAY, '18:00:00') - INTERVAL 2925 SECOND, 429),
  (203, 1, 17, 29, -202, 0, 1, '10.2', 10, 102, 166, 1665, TIMESTAMP(CURDATE() - INTERVAL 1 DAY, '18:00:00') - INTERVAL 2880 SECOND, 319),
  (203, 1, 18, 577, -236, 1, 1, '10.5', 10, 105, 800, 8009, TIMESTAMP(CURDATE() - INTERVAL 1 DAY, '18:00:00') - INTERVAL 2835 SECOND, 610),
  (203, 1, 19, -727, -793, 0, 1, '9.9', 9, 99, 164, 1642, TIMESTAMP(CURDATE() - INTERVAL 1 DAY, '18:00:00') - INTERVAL 2790 SECOND, 772),
  (203, 1, 20, 365, -799, 0, 1, '8.9', 8, 89, 695, 6951, TIMESTAMP(CURDATE() - INTERVAL 1 DAY, '18:00:00') - INTERVAL 2745 SECOND, 278),
  (203, 1, 21, 7, 455, 1, 1, '10.8', 10, 108, 439, 4397, TIMESTAMP(CURDATE() - INTERVAL 1 DAY, '18:00:00') - INTERVAL 2700 SECOND, 621),
  (203, 1, 22, 5, -52, 0, 1, '8.9', 8, 89, 284, 2843, TIMESTAMP(CURDATE() - INTERVAL 1 DAY, '18:00:00') - INTERVAL 2655 SECOND, 773),
  (203, 1, 23, 149, -667, 1, 1, '10.6', 10, 106, 358, 3586, TIMESTAMP(CURDATE() - INTERVAL 1 DAY, '18:00:00') - INTERVAL 2610 SECOND, 113),
  (203, 1, 24, -320, 488, 1, 1, '10.6', 10, 106, 699, 6999, TIMESTAMP(CURDATE() - INTERVAL 1 DAY, '18:00:00') - INTERVAL 2565 SECOND, 498),
  (203, 1, 25, 179, 466, 0, 1, '10.3', 10, 103, 320, 3200, TIMESTAMP(CURDATE() - INTERVAL 1 DAY, '18:00:00') - INTERVAL 2520 SECOND, 225),
  (203, 1, 26, -91, 327, 1, 1, '10.9', 10, 109, 61, 610, TIMESTAMP(CURDATE() - INTERVAL 1 DAY, '18:00:00') - INTERVAL 2475 SECOND, 209),
  (203, 1, 27, -283, -468, 0, 1, '9.2', 9, 92, 790, 7902, TIMESTAMP(CURDATE() - INTERVAL 1 DAY, '18:00:00') - INTERVAL 2430 SECOND, 782),
  (203, 1, 28, -377, -308, 0, 1, '9.9', 9, 99, 340, 3401, TIMESTAMP(CURDATE() - INTERVAL 1 DAY, '18:00:00') - INTERVAL 2385 SECOND, 7),
  (203, 1, 29, 118, 629, 0, 1, '10.0', 10, 100, 445, 4452, TIMESTAMP(CURDATE() - INTERVAL 1 DAY, '18:00:00') - INTERVAL 2340 SECOND, 132),
  (203, 1, 30, -122, 190, 0, 1, '9.3', 9, 93, 725, 7253, TIMESTAMP(CURDATE() - INTERVAL 1 DAY, '18:00:00') - INTERVAL 2295 SECOND, 512);

-- Vor 3 Tagen
INSERT INTO `Scheiben` (`ScheibenID`, `Starterliste`, `StarterlistenID`, `Startzeit`, `StartNr`,
  `Nachname`, `Vorname`, `Geschlecht`, `Land`, `SportpassID`, `StandNr`, `Disziplin`, `DisziplinID`,
  `Klasse`, `KlassenID`, `Verein`, `VereinsID`, `Mannschaft`, `MannschaftsID`, `Rangliste`, `RanglistenID`,
  `Gruppe`, `GruppenID`, `Status`, `Trefferzahl`, `TotalRing`, `TotalRing01`, `BesterTeiler01`, `Zeitstempel`)
VALUES (301, 'Sync-Test', 2, TIMESTAMP(CURDATE() - INTERVAL 3 DAY, '18:00:00') - INTERVAL 6120 SECOND, 301, 'Wolf', 'Tim', 'male', 'GER', 9000301,
  4, 'LG 10m Auflage 30 Schuss', 10410030, 'Herren', 2,
  'SV Testhausen', 7, 'SV Testhausen 2', 2, 'Vereinsmeisterschaft', 3,
  'Gruppe B', 2, 'S', 30, 274, 2929, 44, TIMESTAMP(CURDATE() - INTERVAL 3 DAY, '18:00:00') - INTERVAL 4650 SECOND);
INSERT INTO `Serien` (`ScheibenID`, `Stellung`, `Serie`, `Ring`, `Ring01`) VALUES
  (301, 1, 1, 91, 974),
  (301, 1, 2, 93, 997),
  (301, 1, 3, 90, 958);
INSERT INTO `Treffer` (`ScheibenID`, `Stellung`, `Treffer`, `x`, `y`, `Innenzehner`, `Wertung`, `Text`, `Ring`, `Ring01`, `Teiler01`, `Teiler001`, `Zeitstempel`, `Millisekunden`) VALUES
  (301, 1, 1, -376, -496, 0, 1, '10.3', 10, 103, 182, 1829, TIMESTAMP(CURDATE() - INTERVAL 3 DAY, '18:00:00') - INTERVAL 6000 SECOND, 156),
  (301, 1, 2, 656, 654, 1, 1, '10.7', 10, 107, 676, 6761, TIMESTAMP(CURDATE() - INTERVAL 3 DAY, '18:00:00') - INTERVAL 5955 SECOND, 181),
  (301, 1, 3, 682, 386, 0, 1, '9.7', 9, 97, 510, 5107, TIMESTAMP(CURDATE() - INTERVAL 3 DAY, '18:00:00') - INTERVAL 5910 SECOND, 772),
  (301, 1, 4, 254, 656, 0, 1, '8.8', 8, 88, 598, 5987, TIMESTAMP(CURDATE() - INTERVAL 3 DAY, '18:00:00') - INTERVAL 5865 SECOND, 697),
  (301, 1, 5, 256, 416, 0, 1, '9.8', 9, 98, 655, 6559, TIMESTAMP(CURDATE() - INTERVAL 3 DAY, '18:00:00') - INTERVAL 5820 SECOND, 330),
  (301, 1, 6, 869, 384, 1, 1, '10.9', 10, 109, 328, 3282, TIMESTAMP(CURDATE() - INTERVAL 3 DAY, '18:00:00') - INTERVAL 5775 SECOND, 450),
  (301, 1, 7, -761, 60, 0, 1, '8.7', 8, 87, 457, 4574, TIMESTAMP(CURDATE() - INTERVAL 3 DAY, '18:00:00') - INTERVAL 5730 SECOND, 815),
  (301, 1, 8, -338, 311, 0, 1, '9.9', 9, 99, 62, 625, TIMESTAMP(CURDATE() - INTERVAL 3 DAY, '18:00:00') - INTERVAL 5685 SECOND, 519),
  (301, 1, 9, -749, -265, 0, 1, '8.6', 8, 86, 477, 4777, TIMESTAMP(CURDATE() - INTERVAL 3 DAY, '18:00:00') - INTERVAL 5640 SECOND, 38),
  (301, 1, 10, -784, -145, 0, 1, '10.0', 10, 100, 856, 8564, TIMESTAMP(CURDATE() - INTERVAL 3 DAY, '18:00:00') - INTERVAL 5595 SECOND, 78),
  (301, 1, 11, 420, 869, 0, 1, '8.8', 8, 88, 880, 8801, TIMESTAMP(CURDATE() - INTERVAL 3 DAY, '18:00:00') - INTERVAL 5550 SECOND, 629),
  (301, 1, 12, 316, 138, 0, 1, '9.6', 9, 96, 398, 3987, TIMESTAMP(CURDATE() - INTERVAL 3 DAY, '18:00:00') - INTERVAL 5505 SECOND, 594),
  (301, 1, 13, 235, 721, 1, 1, '10.4', 10, 104, 761, 7610, TIMESTAMP(CURDATE() - INTERVAL 3 DAY, '18:00:00') - INTERVAL 5460 SECOND, 460),
  (301, 1, 14, 758, 270, 0, 1, '9.9', 9, 99, 672, 6723, TIMESTAMP(CURDATE() - INTERVAL 3 DAY, '18:00:00') - INTERVAL 5415 SECOND, 329),
  (301, 1, 15, 339, 74, 1, 1, '10.4', 10, 104, 518, 5182, TIMESTAMP(CURDATE() - INTERVAL 3 DAY, '18:00:00') - INTERVAL 5370 SECOND, 980),
  (301, 1, 16, -774, 22, 0, 1, '9.8', 9, 98, 110, 1105, TIMESTAMP(CURDATE() - INTERVAL 3 DAY, '18:00:00') - INTERVAL 5325 SECOND, 731),
  (301, 1, 17, -728, 133, 1, 1, '10.8', 10, 108, 666, 6662, TIMESTAMP(CURDATE() - INTERVAL 3 DAY, '18:00:00') - INTERVAL 5280 SECOND, 40),
  (301, 1, 18, -393, 549, 1, 1, '10.6', 10, 106, 453, 4537, TIMESTAMP(CURDATE() - INTERVAL 3 DAY, '18:00:00') - INTERVAL 5235 SECOND, 536),
  (301, 1, 19, 170, 348, 0, 1, '9.9', 9, 99, 167, 1675, TIMESTAMP(CURDATE() - INTERVAL 3 DAY, '18:00:00') - INTERVAL 5190 SECOND, 381),
  (301, 1, 20, -321, -107, 0, 1, '9.5', 9, 95, 423, 4235, TIMESTAMP(CURDATE() - INTERVAL 3 DAY, '18:00:00') - INTERVAL 5145 SECOND, 695),
  (301, 1, 21, 324, -793, 0, 1, '8.9', 8, 89, 813, 8135, TIMESTAMP(CURDATE() - INTERVAL 3 DAY, '18:00:00') - INTERVAL 5100 SECOND, 67),
  (301, 1, 22, -225, -707, 0, 1, '9.8', 9, 98, 576, 5766, TIMESTAMP(CURDATE() - INTERVAL 3 DAY, '18:00:00') - INTERVAL 5055 SECOND, 290),
  (301, 1, 23, -384, 582, 0, 1, '8.6', 8, 86, 877, 8779, TIMESTAMP(CURDATE() - INTERVAL 3 DAY, '18:00:00') - INTERVAL 5010 SECOND, 894),
  (301, 1, 24, -593, -218, 0, 1, '9.6', 9, 96, 88, 889, TIMESTAMP(CURDATE() - INTERVAL 3 DAY, '18:00:00') - INTERVAL 4965 SECOND, 679),
  (301, 1, 25, -611, -184, 0, 1, '9.1', 9, 91, 322, 3226, TIMESTAMP(CURDATE() - INTERVAL 3 DAY, '18:00:00') - INTERVAL 4920 SECOND, 132),
  (301, 1, 26, 318, 551, 1, 1, '10.5', 10, 105, 91, 914, TIMESTAMP(CURDATE() - INTERVAL 3 DAY, '18:00:00') - INTERVAL 4875 SECOND, 572),
  (301, 1, 27, -129, 417, 0, 1, '10.0', 10, 100, 815, 8155, TIMESTAMP(CURDATE() - INTERVAL 3 DAY, '18:00:00') - INTERVAL 4830 SECOND, 832),
  (301, 1, 28, -639, 472, 1, 1, '10.8', 10, 108, 724, 7248, TIMESTAMP(CURDATE() - INTERVAL 3 DAY, '18:00:00') - INTERVAL 4785 SECOND, 95),
  (301, 1, 29, 423, 473, 0, 1, '9.7', 9, 97, 438, 4388, TIMESTAMP(CURDATE() - INTERVAL 3 DAY, '18:00:00') - INTERVAL 4740 SECOND, 370),
  (301, 1, 30, -863, -158, 0, 1, '8.8', 8, 88, 321, 3212, TIMESTAMP(CURDATE() - INTERVAL 3 DAY, '18:00:00') - INTERVAL 4695 SECOND, 973);

INSERT INTO `Scheiben` (`ScheibenID`, `Starterliste`, `StarterlistenID`, `Startzeit`, `StartNr`,
  `Nachname`, `Vorname`, `Geschlecht`, `Land`, `SportpassID`, `StandNr`, `Disziplin`, `DisziplinID`,
  `Klasse`, `KlassenID`, `Verein`, `VereinsID`, `Mannschaft`, `MannschaftsID`, `Rangliste`, `RanglistenID`,
  `Gruppe`, `GruppenID`, `Status`, `Trefferzahl`, `TotalRing`, `TotalRing01`, `BesterTeiler01`, `Zeitstempel`)
VALUES (302, 'Sync-Test', 2, TIMESTAMP(CURDATE() - INTERVAL 3 DAY, '18:00:00') - INTERVAL 4320 SECOND, 302, 'Mueller', 'Anna', 'female', 'GER', 9000302,
  1, 'LG 10m 20 Schuss', 10110020, 'Damen', 1,
  'SV Testhausen', 7, 'SV Testhausen 1', 1, 'Vereinsmeisterschaft', 3,
  'Gruppe A', 1, 'S', 20, 185, 1932, 27, TIMESTAMP(CURDATE() - INTERVAL 3 DAY, '18:00:00') - INTERVAL 3300 SECOND);
INSERT INTO `Serien` (`ScheibenID`, `Stellung`, `Serie`, `Ring`, `Ring01`) VALUES
  (302, 1, 1, 89, 926),
  (302, 1, 2, 96, 1006);
INSERT INTO `Treffer` (`ScheibenID`, `Stellung`, `Treffer`, `x`, `y`, `Innenzehner`, `Wertung`, `Text`, `Ring`, `Ring01`, `Teiler01`, `Teiler001`, `Zeitstempel`, `Millisekunden`) VALUES
  (302, 1, 1, 633, 705, 0, 1, '9.2', 9, 92, 464, 4643, TIMESTAMP(CURDATE() - INTERVAL 3 DAY, '18:00:00') - INTERVAL 4200 SECOND, 546),
  (302, 1, 2, -411, -267, 0, 1, '9.6', 9, 96, 833, 8337, TIMESTAMP(CURDATE() - INTERVAL 3 DAY, '18:00:00') - INTERVAL 4155 SECOND, 925),
  (302, 1, 3, 810, -503, 0, 1, '10.1', 10, 101, 381, 3819, TIMESTAMP(CURDATE() - INTERVAL 3 DAY, '18:00:00') - INTERVAL 4110 SECOND, 451),
  (302, 1, 4, 45, 675, 0, 1, '9.2', 9, 92, 293, 2936, TIMESTAMP(CURDATE() - INTERVAL 3 DAY, '18:00:00') - INTERVAL 4065 SECOND, 514),
  (302, 1, 5, 180, -43, 0, 1, '9.3', 9, 93, 170, 1703, TIMESTAMP(CURDATE() - INTERVAL 3 DAY, '18:00:00') - INTERVAL 4020 SECOND, 820),
  (302, 1, 6, 338, -617, 0, 1, '9.0', 9, 90, 898, 8984, TIMESTAMP(CURDATE() - INTERVAL 3 DAY, '18:00:00') - INTERVAL 3975 SECOND, 53),
  (302, 1, 7, 413, 84, 0, 1, '9.0', 9, 90, 900, 9005, TIMESTAMP(CURDATE() - INTERVAL 3 DAY, '18:00:00') - INTERVAL 3930 SECOND, 567),
  (302, 1, 8, -690, 556, 0, 1, '8.8', 8, 88, 871, 8718, TIMESTAMP(CURDATE() - INTERVAL 3 DAY, '18:00:00') - INTERVAL 3885 SECOND, 871),
  (302, 1, 9, -645, -317, 0, 1, '9.5', 9, 95, 90, 902, TIMESTAMP(CURDATE() - INTERVAL 3 DAY, '18:00:00') - INTERVAL 3840 SECOND, 279),
  (302, 1, 10, 20, 151, 0, 1, '8.9', 8, 89, 155, 1556, TIMESTAMP(CURDATE() - INTERVAL 3 DAY, '18:00:00') - INTERVAL 3795 SECOND, 93),
  (302, 1, 11, -446, 772, 0, 1, '10.2', 10, 102, 466, 4665, TIMESTAMP(CURDATE() - INTERVAL 3 DAY, '18:00:00') - INTERVAL 3750 SECOND, 952),
  (302, 1, 12, -846, -51, 0, 1, '10.3', 10, 103, 59, 596, TIMESTAMP(CURDATE() - INTERVAL 3 DAY, '18:00:00') - INTERVAL 3705 SECOND, 514),
  (302, 1, 13, -135, -418, 1, 1, '10.9', 10, 109, 400, 4001, TIMESTAMP(CURDATE() - INTERVAL 3 DAY, '18:00:00') - INTERVAL 3660 SECOND, 383),
  (302, 1, 14, -441, -843, 0, 1, '10.2', 10, 102, 331, 3311, TIMESTAMP(CURDATE() - INTERVAL 3 DAY, '18:00:00') - INTERVAL 3615 SECOND, 859),
  (302, 1, 15, 563, 431, 0, 1, '8.7', 8, 87, 348, 3482, TIMESTAMP(CURDATE() - INTERVAL 3 DAY, '18:00:00') - INTERVAL 3570 SECOND, 140),
  (302, 1, 16, -822, -313, 1, 1, '10.7', 10, 107, 854, 8547, TIMESTAMP(CURDATE() - INTERVAL 3 DAY, '18:00:00') - INTERVAL 3525 SECOND, 712),
  (302, 1, 17, 802, -616, 0, 1, '9.6', 9, 96, 782, 7827, TIMESTAMP(CURDATE() - INTERVAL 3 DAY, '18:00:00') - INTERVAL 3480 SECOND, 459),
  (302, 1, 18, 360, -890, 1, 1, '10.5', 10, 105, 86, 860, TIMESTAMP(CURDATE() - INTERVAL 3 DAY, '18:00:00') - INTERVAL 3435 SECOND, 262),
  (302, 1, 19, -459, 810, 0, 1, '9.0', 9, 90, 158, 1588, TIMESTAMP(CURDATE() - INTERVAL 3 DAY, '18:00:00') - INTERVAL 3390 SECOND, 962),
  (302, 1, 20, 589, 346, 1, 1, '10.5', 10, 105, 545, 5456, TIMESTAMP(CURDATE() - INTERVAL 3 DAY, '18:00:00') - INTERVAL 3345 SECOND, 113);
