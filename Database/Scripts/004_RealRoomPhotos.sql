-- =============================================================================
-- StayFlow — Remplacement des illustrations SVG par les vraies photos PNG
-- Cible : table `ImagesChambre` pour Standard et Supérieure
-- Note : optionnel en production car le frontend convertit aussi automatiquement
--        /rooms/standard.svg -> /rooms/standard.png et /rooms/superieure.svg -> /rooms/superieure.png.
-- =============================================================================

SET NAMES utf8mb4;

START TRANSACTION;

UPDATE `ImagesChambre`
SET `Url` = '/rooms/standard.png'
WHERE `Url` = '/rooms/standard.svg';

UPDATE `ImagesChambre`
SET `Url` = '/rooms/superieure.png'
WHERE `Url` = '/rooms/superieure.svg';

COMMIT;

SELECT t.`Nom`, ic.`Ordre`, ic.`Url`
FROM `TypesChambre` t
LEFT JOIN `ImagesChambre` ic ON ic.`TypeChambreId` = t.`Id`
ORDER BY t.`PrixBase`, ic.`Ordre`;
