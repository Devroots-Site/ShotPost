-- =====================================================================
-- Aenderung simulieren (nach Database/testdaten-sync.sql und einem ersten Sync)
--
-- Die Aufsicht korrigiert bei Anna Mueller (ScheibenID 101) den 2. Treffer um
-- +1,0 Ringe. Die Scheibe hat danach einen neuen Hash und muss beim naechsten
-- Sync als "Geaendert" erneut gesendet werden. Mehrfach ausfuehren = weitere Aenderung.
--
-- Einspielen (Beispiel V9):
--   docker exec -i shotpost-ssmdb-v9 mariadb -ushotpost -pshotpost ssmdb2_v9 < Database/testdaten-aenderung.sql
-- =====================================================================

UPDATE `Treffer`
SET `Ring01` = `Ring01` + 10, `Ring` = `Ring` + 1, `Text` = FORMAT((`Ring01` + 10) / 10, 1)
WHERE `ScheibenID` = 101 AND `Stellung` = 1 AND `Treffer` = 2;

UPDATE `Serien`
SET `Ring01` = `Ring01` + 10, `Ring` = `Ring` + 1
WHERE `ScheibenID` = 101 AND `Stellung` = 1 AND `Serie` = 1;

UPDATE `Scheiben`
SET `TotalRing01` = `TotalRing01` + 10, `TotalRing` = `TotalRing` + 1
WHERE `ScheibenID` = 101;
