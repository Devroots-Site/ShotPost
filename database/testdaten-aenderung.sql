-- =====================================================================
-- Simulate a change (after Database/testdaten-sync.sql and a first sync)
--
-- The range officer corrects Anna Mueller's 2nd Treffer (ScheibenID 101) by
-- +1.0 rings. The Scheibe then has a new hash and must be sent again as
-- "Geaendert" on the next sync. Running it again = another change.
--
-- Import (example V9):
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
