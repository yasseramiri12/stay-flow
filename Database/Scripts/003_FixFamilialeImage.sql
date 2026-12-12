-- =============================================================================
-- StayFlow — Correction ciblée de l'image principale de « Familiale Jardin »
-- Cible : table `ImagesChambre`, TypeChambreId = c4010001-7b10-4c9a-9a01-000000000004
-- Garanties :
--   * Ne supprime aucune ligne ni aucune autre image.
--   * Ne modifie aucune autre catégorie de chambre.
--   * Idempotent (peut être réexécuté sans effet secondaire).
-- =============================================================================

SET NAMES utf8mb4;

START TRANSACTION;

UPDATE `ImagesChambre`
SET `Url` = '/rooms/familiale.png'
WHERE `TypeChambreId` = 'c4010001-7b10-4c9a-9a01-000000000004'
  AND `Ordre` = 0;

-- Filet de sécurité : si aucune image d'ordre 0 n'existait pour Familiale Jardin, l'insérer uniquement si le type existe
INSERT INTO `ImagesChambre` (`Id`, `Url`, `Ordre`, `TypeChambreId`)
SELECT 'c4020005-7b10-4c9a-9a02-000000000005', '/rooms/familiale.png', 0, t.`Id`
FROM `TypesChambre` t
WHERE t.`Id` = 'c4010001-7b10-4c9a-9a01-000000000004'
  AND NOT EXISTS (
      SELECT 1
      FROM `ImagesChambre` ic
      WHERE ic.`TypeChambreId` = 'c4010001-7b10-4c9a-9a01-000000000004'
        AND ic.`Ordre` = 0
  );

COMMIT;

-- Vérification finale de toutes les images par catégorie
SELECT t.`Id` AS `TypeChambreId`, t.`Nom`, ic.`Ordre`, ic.`Url`
FROM `TypesChambre` t
LEFT JOIN `ImagesChambre` ic ON ic.`TypeChambreId` = t.`Id`
ORDER BY t.`PrixBase`, ic.`Ordre`;
