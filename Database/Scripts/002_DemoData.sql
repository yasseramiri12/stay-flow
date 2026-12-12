-- =============================================================================
-- StayFlow (Maison Étoile) — Jeu de données de démonstration réaliste et idempotent
-- Cible : MySQL 8.0 — Base `hotel_reservation`
-- Schéma de référence : Database/Scripts/001_InitialCreate.sql (12 tables métier)
--
-- Garanties de sécurité et d'intégrité :
--   * Aucune instruction DROP DATABASE, DROP TABLE, TRUNCATE ou DELETE.
--   * FOREIGN_KEY_CHECKS maintenu actif (aucun contournement de contraintes).
--   * Préserve intégralement les comptes existants (dont l'administrateur initial),
--     leurs mots de passe, ainsi que les types/chambres/réservations déjà présents.
--   * Idempotent : peut être réexécuté plusieurs fois sans créer de doublons.
--   * Données strictement fictives (@demo.stayflow.ma), aucune donnée personnelle réelle.
--   * Empreintes MotDePasseHash générées avec l'algorithme réel Pbkdf2PasswordHasher
--     (PBKDF2-HMAC-SHA256, 100 000 itérations, sel aléatoire 16 octets, clé 32 octets).
-- =============================================================================

SET NAMES utf8mb4;

START TRANSACTION;

-- =============================================================================
-- 1. TYPES DE CHAMBRES (préserve Standard, Supérieure, Suite + ajoute 2 catégories)
-- =============================================================================

INSERT INTO `TypesChambre` (`Id`, `Nom`, `Description`, `Capacite`, `PrixBase`, `Equipements`)
SELECT '1d468188-5296-44df-8aed-d4519bf485b8', 'Standard',
       'Chambre confortable pour 2 personnes', 2, 100.00, 'WiFi, TV, Climatisation'
FROM DUAL
WHERE NOT EXISTS (SELECT 1 FROM `TypesChambre` WHERE `Nom` = 'Standard');

INSERT INTO `TypesChambre` (`Id`, `Nom`, `Description`, `Capacite`, `PrixBase`, `Equipements`)
SELECT '5da2064e-2bcf-4bf6-a94d-a3e93a37050a', 'Supérieure',
       'Chambre spacieuse avec vue jardin', 3, 150.00, 'WiFi, TV, Minibar, Balcon'
FROM DUAL
WHERE NOT EXISTS (SELECT 1 FROM `TypesChambre` WHERE `Nom` = 'Supérieure');

INSERT INTO `TypesChambre` (`Id`, `Nom`, `Description`, `Capacite`, `PrixBase`, `Equipements`)
SELECT '897c3694-7964-4ad7-9f84-2cb2799ddd97', 'Suite',
       'Suite luxueuse avec salon séparé', 4, 260.00, 'WiFi, TV 4K, Jacuzzi, Balcon, Petit-déjeuner'
FROM DUAL
WHERE NOT EXISTS (SELECT 1 FROM `TypesChambre` WHERE `Nom` = 'Suite');

INSERT INTO `TypesChambre` (`Id`, `Nom`, `Description`, `Capacite`, `PrixBase`, `Equipements`)
SELECT 'c4010001-7b10-4c9a-9a01-000000000004', 'Familiale Jardin',
       'Chambre familiale lumineuse ouvrant sur le patio arboré, idéale pour les séjours en famille.',
       4, 210.00, 'WiFi, TV 4K, Climatisation, Terrasse privée, Machine expresso, Lit bébé sur demande'
FROM DUAL
WHERE NOT EXISTS (SELECT 1 FROM `TypesChambre` WHERE `Nom` = 'Familiale Jardin');

INSERT INTO `TypesChambre` (`Id`, `Nom`, `Description`, `Capacite`, `PrixBase`, `Equipements`)
SELECT 'c4010002-7b10-4c9a-9a01-000000000005', 'Suite Royale Atlas',
       'Suite panoramique au dernier étage avec salon marocain privatif, terrasse vue Atlas et accueil VIP.',
       5, 420.00, 'WiFi Fibre, TV OLED, Climatisation réversible, Hammam privatif, Terrasse panoramique, Petit-déjeuner inclus'
FROM DUAL
WHERE NOT EXISTS (SELECT 1 FROM `TypesChambre` WHERE `Nom` = 'Suite Royale Atlas');

-- Résolution dynamique des identifiants réels en base (préserve les GUID déjà seedés)
SET @type_standard   = (SELECT `Id` FROM `TypesChambre` WHERE `Nom` = 'Standard' LIMIT 1);
SET @type_superieure = (SELECT `Id` FROM `TypesChambre` WHERE `Nom` = 'Supérieure' LIMIT 1);
SET @type_suite      = (SELECT `Id` FROM `TypesChambre` WHERE `Nom` = 'Suite' LIMIT 1);
SET @type_familiale  = (SELECT `Id` FROM `TypesChambre` WHERE `Nom` = 'Familiale Jardin' LIMIT 1);
SET @type_royale     = (SELECT `Id` FROM `TypesChambre` WHERE `Nom` = 'Suite Royale Atlas' LIMIT 1);

-- =============================================================================
-- 2. IMAGES DES TYPES DE CHAMBRES (galerie ordonnée par catégorie)
-- =============================================================================

INSERT INTO `ImagesChambre` (`Id`, `Url`, `Ordre`, `TypeChambreId`)
SELECT 'c4020001-7b10-4c9a-9a02-000000000001', '/rooms/standard.svg', 0, @type_standard
FROM DUAL
WHERE NOT EXISTS (SELECT 1 FROM `ImagesChambre` WHERE `TypeChambreId` = @type_standard AND `Ordre` = 0);

INSERT INTO `ImagesChambre` (`Id`, `Url`, `Ordre`, `TypeChambreId`)
SELECT 'c4020002-7b10-4c9a-9a02-000000000002', '/rooms/superieure.svg', 0, @type_superieure
FROM DUAL
WHERE NOT EXISTS (SELECT 1 FROM `ImagesChambre` WHERE `TypeChambreId` = @type_superieure AND `Ordre` = 0);

INSERT INTO `ImagesChambre` (`Id`, `Url`, `Ordre`, `TypeChambreId`)
SELECT 'c4020003-7b10-4c9a-9a02-000000000003', '/hotel-suite.png', 0, @type_suite
FROM DUAL
WHERE NOT EXISTS (SELECT 1 FROM `ImagesChambre` WHERE `TypeChambreId` = @type_suite AND `Ordre` = 0);

INSERT INTO `ImagesChambre` (`Id`, `Url`, `Ordre`, `TypeChambreId`)
SELECT 'c4020004-7b10-4c9a-9a02-000000000004', '/rooms/suite.svg', 1, @type_suite
FROM DUAL
WHERE NOT EXISTS (SELECT 1 FROM `ImagesChambre` WHERE `TypeChambreId` = @type_suite AND `Ordre` = 1);

INSERT INTO `ImagesChambre` (`Id`, `Url`, `Ordre`, `TypeChambreId`)
SELECT 'c4020005-7b10-4c9a-9a02-000000000005', '/rooms/familiale.png', 0, @type_familiale
FROM DUAL
WHERE NOT EXISTS (SELECT 1 FROM `ImagesChambre` WHERE `TypeChambreId` = @type_familiale AND `Ordre` = 0);

INSERT INTO `ImagesChambre` (`Id`, `Url`, `Ordre`, `TypeChambreId`)
SELECT 'c4020006-7b10-4c9a-9a02-000000000006', '/hotel-suite.png', 0, @type_royale
FROM DUAL
WHERE NOT EXISTS (SELECT 1 FROM `ImagesChambre` WHERE `TypeChambreId` = @type_royale AND `Ordre` = 0);

INSERT INTO `ImagesChambre` (`Id`, `Url`, `Ordre`, `TypeChambreId`)
SELECT 'c4020007-7b10-4c9a-9a02-000000000007', '/rooms/suite.svg', 1, @type_royale
FROM DUAL
WHERE NOT EXISTS (SELECT 1 FROM `ImagesChambre` WHERE `TypeChambreId` = @type_royale AND `Ordre` = 1);

-- =============================================================================
-- 3. RÈGLES TARIFAIRES (couvre les 4 stratégies : Saisonniere, WeekEnd, DerniereMinute, Fidelite)
-- =============================================================================

INSERT INTO `ReglesTarifaires` (`Id`, `Nom`, `Type`, `Coefficient`, `DateDebut`, `DateFin`, `TypeChambreId`)
SELECT 'c4030001-7b10-4c9a-9a03-000000000001', 'Haute Saison Fêtes', 'Saisonniere', 1.2500,
       '2026-12-20 00:00:00.000000', '2027-01-05 00:00:00.000000', @type_royale
FROM DUAL
WHERE NOT EXISTS (SELECT 1 FROM `ReglesTarifaires` WHERE `TypeChambreId` = @type_royale AND `Nom` = 'Haute Saison Fêtes');

INSERT INTO `ReglesTarifaires` (`Id`, `Nom`, `Type`, `Coefficient`, `DateDebut`, `DateFin`, `TypeChambreId`)
SELECT 'c4030002-7b10-4c9a-9a03-000000000002', 'Offre Dernière Minute Hiver', 'DerniereMinute', 0.8500,
       '2026-11-01 00:00:00.000000', '2027-03-31 00:00:00.000000', @type_standard
FROM DUAL
WHERE NOT EXISTS (SELECT 1 FROM `ReglesTarifaires` WHERE `TypeChambreId` = @type_standard AND `Nom` = 'Offre Dernière Minute Hiver');

INSERT INTO `ReglesTarifaires` (`Id`, `Nom`, `Type`, `Coefficient`, `DateDebut`, `DateFin`, `TypeChambreId`)
SELECT 'c4030003-7b10-4c9a-9a03-000000000003', 'Week-end Famille', 'WeekEnd', 1.1000,
       '2026-01-01 00:00:00.000000', '2028-12-31 00:00:00.000000', @type_familiale
FROM DUAL
WHERE NOT EXISTS (SELECT 1 FROM `ReglesTarifaires` WHERE `TypeChambreId` = @type_familiale AND `Nom` = 'Week-end Famille');

INSERT INTO `ReglesTarifaires` (`Id`, `Nom`, `Type`, `Coefficient`, `DateDebut`, `DateFin`, `TypeChambreId`)
SELECT 'c4030004-7b10-4c9a-9a03-000000000004', 'Privilège Fidélité Royale', 'Fidelite', 0.9000,
       '2026-01-01 00:00:00.000000', '2028-12-31 00:00:00.000000', @type_royale
FROM DUAL
WHERE NOT EXISTS (SELECT 1 FROM `ReglesTarifaires` WHERE `TypeChambreId` = @type_royale AND `Nom` = 'Privilège Fidélité Royale');

-- =============================================================================
-- 4. CHAMBRES (préserve 101..301 + ajoute 8 chambres couvrant les 4 statuts)
-- =============================================================================

INSERT INTO `Chambres` (`Id`, `Numero`, `Etage`, `Statut`, `TypeChambreId`)
SELECT '57271f9d-31a0-4333-9d71-7f5ae19b1343', '301', 3, 'Disponible', @type_suite
FROM DUAL
WHERE NOT EXISTS (SELECT 1 FROM `Chambres` WHERE `Numero` = '301');

INSERT INTO `Chambres` (`Id`, `Numero`, `Etage`, `Statut`, `TypeChambreId`)
SELECT 'c4040001-7b10-4c9a-9a04-000000000104', '104', 1, 'Disponible', @type_standard
FROM DUAL
WHERE NOT EXISTS (SELECT 1 FROM `Chambres` WHERE `Numero` = '104');

INSERT INTO `Chambres` (`Id`, `Numero`, `Etage`, `Statut`, `TypeChambreId`)
SELECT 'c4040002-7b10-4c9a-9a04-000000000105', '105', 1, 'HorsService', @type_standard
FROM DUAL
WHERE NOT EXISTS (SELECT 1 FROM `Chambres` WHERE `Numero` = '105');

INSERT INTO `Chambres` (`Id`, `Numero`, `Etage`, `Statut`, `TypeChambreId`)
SELECT 'c4040003-7b10-4c9a-9a04-000000000203', '203', 2, 'Occupee', @type_superieure
FROM DUAL
WHERE NOT EXISTS (SELECT 1 FROM `Chambres` WHERE `Numero` = '203');

INSERT INTO `Chambres` (`Id`, `Numero`, `Etage`, `Statut`, `TypeChambreId`)
SELECT 'c4040004-7b10-4c9a-9a04-000000000204', '204', 2, 'Disponible', @type_familiale
FROM DUAL
WHERE NOT EXISTS (SELECT 1 FROM `Chambres` WHERE `Numero` = '204');

INSERT INTO `Chambres` (`Id`, `Numero`, `Etage`, `Statut`, `TypeChambreId`)
SELECT 'c4040005-7b10-4c9a-9a04-000000000205', '205', 2, 'Nettoyage', @type_familiale
FROM DUAL
WHERE NOT EXISTS (SELECT 1 FROM `Chambres` WHERE `Numero` = '205');

INSERT INTO `Chambres` (`Id`, `Numero`, `Etage`, `Statut`, `TypeChambreId`)
SELECT 'c4040006-7b10-4c9a-9a04-000000000302', '302', 3, 'Occupee', @type_suite
FROM DUAL
WHERE NOT EXISTS (SELECT 1 FROM `Chambres` WHERE `Numero` = '302');

INSERT INTO `Chambres` (`Id`, `Numero`, `Etage`, `Statut`, `TypeChambreId`)
SELECT 'c4040007-7b10-4c9a-9a04-000000000401', '401', 4, 'Disponible', @type_royale
FROM DUAL
WHERE NOT EXISTS (SELECT 1 FROM `Chambres` WHERE `Numero` = '401');

INSERT INTO `Chambres` (`Id`, `Numero`, `Etage`, `Statut`, `TypeChambreId`)
SELECT 'c4040008-7b10-4c9a-9a04-000000000402', '402', 4, 'Disponible', @type_royale
FROM DUAL
WHERE NOT EXISTS (SELECT 1 FROM `Chambres` WHERE `Numero` = '402');

SET @chambre_104 = (SELECT `Id` FROM `Chambres` WHERE `Numero` = '104' LIMIT 1);
SET @chambre_105 = (SELECT `Id` FROM `Chambres` WHERE `Numero` = '105' LIMIT 1);
SET @chambre_203 = (SELECT `Id` FROM `Chambres` WHERE `Numero` = '203' LIMIT 1);
SET @chambre_204 = (SELECT `Id` FROM `Chambres` WHERE `Numero` = '204' LIMIT 1);
SET @chambre_205 = (SELECT `Id` FROM `Chambres` WHERE `Numero` = '205' LIMIT 1);
SET @chambre_301 = (SELECT `Id` FROM `Chambres` WHERE `Numero` = '301' LIMIT 1);
SET @chambre_302 = (SELECT `Id` FROM `Chambres` WHERE `Numero` = '302' LIMIT 1);
SET @chambre_401 = (SELECT `Id` FROM `Chambres` WHERE `Numero` = '401' LIMIT 1);
SET @chambre_402 = (SELECT `Id` FROM `Chambres` WHERE `Numero` = '402' LIMIT 1);

-- =============================================================================
-- 5. UTILISATEURS & EMPLOYÉS FICTIFS (ne modifie aucun compte ni mot de passe existant)
-- =============================================================================

INSERT INTO `Utilisateurs` (`Id`, `Email`, `MotDePasseHash`, `EstActif`)
SELECT 'c4050001-7b10-4c9a-9a05-000000000001', 'salma.benali@demo.stayflow.ma',
       '100000.JYCu84gv5qCxBA03zpeg7w==.IBy2c/QUvKFGezbCfrLqH8FZ2xVhJCgF37M51H8igNk=', 1
FROM DUAL
WHERE NOT EXISTS (SELECT 1 FROM `Utilisateurs` WHERE `Email` = 'salma.benali@demo.stayflow.ma');

INSERT INTO `Employes` (`Id`, `Poste`, `Role`, `DateEmbauche`)
SELECT u.`Id`, 'Responsable Hébergement', 'Admin', '2024-03-15 00:00:00.000000'
FROM `Utilisateurs` u
WHERE u.`Email` = 'salma.benali@demo.stayflow.ma'
  AND NOT EXISTS (SELECT 1 FROM `Employes` e WHERE e.`Id` = u.`Id`);

INSERT INTO `Utilisateurs` (`Id`, `Email`, `MotDePasseHash`, `EstActif`)
SELECT 'c4050002-7b10-4c9a-9a05-000000000002', 'karim.tazi@demo.stayflow.ma',
       '100000.H193YjBSUlgJPSdzWoUR0g==.wc1FNFY9tTvMU4tUlGCqR5zJcRslrRzVFiGJEio8KLI=', 1
FROM DUAL
WHERE NOT EXISTS (SELECT 1 FROM `Utilisateurs` WHERE `Email` = 'karim.tazi@demo.stayflow.ma');

INSERT INTO `Employes` (`Id`, `Poste`, `Role`, `DateEmbauche`)
SELECT u.`Id`, 'Chef de Réception', 'Receptionniste', '2025-01-10 00:00:00.000000'
FROM `Utilisateurs` u
WHERE u.`Email` = 'karim.tazi@demo.stayflow.ma'
  AND NOT EXISTS (SELECT 1 FROM `Employes` e WHERE e.`Id` = u.`Id`);

INSERT INTO `Utilisateurs` (`Id`, `Email`, `MotDePasseHash`, `EstActif`)
SELECT 'c4050003-7b10-4c9a-9a05-000000000003', 'ines.mansouri@demo.stayflow.ma',
       '100000.+jrC7QqmccM1OeNR07Ej2w==.fu4wOhxLsytzDGaN+mzCfcyt3L6iUzatRYgMoKdj5Nw=', 1
FROM DUAL
WHERE NOT EXISTS (SELECT 1 FROM `Utilisateurs` WHERE `Email` = 'ines.mansouri@demo.stayflow.ma');

INSERT INTO `Employes` (`Id`, `Poste`, `Role`, `DateEmbauche`)
SELECT u.`Id`, 'Réceptionniste de Nuit', 'Receptionniste', '2025-06-01 00:00:00.000000'
FROM `Utilisateurs` u
WHERE u.`Email` = 'ines.mansouri@demo.stayflow.ma'
  AND NOT EXISTS (SELECT 1 FROM `Employes` e WHERE e.`Id` = u.`Id`);

SET @emp_salma = (SELECT `Id` FROM `Utilisateurs` WHERE `Email` = 'salma.benali@demo.stayflow.ma' LIMIT 1);
SET @emp_karim = (SELECT `Id` FROM `Utilisateurs` WHERE `Email` = 'karim.tazi@demo.stayflow.ma' LIMIT 1);
SET @emp_ines  = (SELECT `Id` FROM `Utilisateurs` WHERE `Email` = 'ines.mansouri@demo.stayflow.ma' LIMIT 1);

-- =============================================================================
-- 6. UTILISATEURS & CLIENTS FICTIFS (8 clients internationaux et marocains)
-- =============================================================================

INSERT INTO `Utilisateurs` (`Id`, `Email`, `MotDePasseHash`, `EstActif`)
SELECT 'c4060001-7b10-4c9a-9a06-000000000001', 'mehdi.alaoui@demo.stayflow.ma',
       '100000.U0azHQv6WdqdKa4JpIITGQ==.zsltZxpT5bEE2O6Wrc+XHblNZnDro1VkrUb4SqVn2Ow=', 1
FROM DUAL
WHERE NOT EXISTS (SELECT 1 FROM `Utilisateurs` WHERE `Email` = 'mehdi.alaoui@demo.stayflow.ma');

INSERT INTO `Clients` (`Id`, `Nom`, `Prenom`, `Telephone`, `Pays`, `PointsFidelite`)
SELECT u.`Id`, 'Alaoui', 'Mehdi', '+212 6 61 00 10 01', 'Maroc', 180
FROM `Utilisateurs` u
WHERE u.`Email` = 'mehdi.alaoui@demo.stayflow.ma'
  AND NOT EXISTS (SELECT 1 FROM `Clients` c WHERE c.`Id` = u.`Id`);

INSERT INTO `Utilisateurs` (`Id`, `Email`, `MotDePasseHash`, `EstActif`)
SELECT 'c4060002-7b10-4c9a-9a06-000000000002', 'claire.moreau@demo.stayflow.ma',
       '100000.7rrtOgYJDmOfkyRfF0eg3w==.EGhfvkH1DYn7sWy/Rfqw477aBZ1PDV/UdOv6VykYV6w=', 1
FROM DUAL
WHERE NOT EXISTS (SELECT 1 FROM `Utilisateurs` WHERE `Email` = 'claire.moreau@demo.stayflow.ma');

INSERT INTO `Clients` (`Id`, `Nom`, `Prenom`, `Telephone`, `Pays`, `PointsFidelite`)
SELECT u.`Id`, 'Moreau', 'Claire', '+33 6 00 00 20 02', 'France', 120
FROM `Utilisateurs` u
WHERE u.`Email` = 'claire.moreau@demo.stayflow.ma'
  AND NOT EXISTS (SELECT 1 FROM `Clients` c WHERE c.`Id` = u.`Id`);

INSERT INTO `Utilisateurs` (`Id`, `Email`, `MotDePasseHash`, `EstActif`)
SELECT 'c4060003-7b10-4c9a-9a06-000000000003', 'omar.berrada@demo.stayflow.ma',
       '100000.LLu4B7tKJv3HM+pDSU4TRA==.VUhXAKoNg/dtydsDpBsJqBH0oEZ6DeoA5CdSjO5D81E=', 1
FROM DUAL
WHERE NOT EXISTS (SELECT 1 FROM `Utilisateurs` WHERE `Email` = 'omar.berrada@demo.stayflow.ma');

INSERT INTO `Clients` (`Id`, `Nom`, `Prenom`, `Telephone`, `Pays`, `PointsFidelite`)
SELECT u.`Id`, 'Berrada', 'Omar', '+212 6 62 00 30 03', 'Maroc', 45
FROM `Utilisateurs` u
WHERE u.`Email` = 'omar.berrada@demo.stayflow.ma'
  AND NOT EXISTS (SELECT 1 FROM `Clients` c WHERE c.`Id` = u.`Id`);

INSERT INTO `Utilisateurs` (`Id`, `Email`, `MotDePasseHash`, `EstActif`)
SELECT 'c4060004-7b10-4c9a-9a06-000000000004', 'sofia.rossi@demo.stayflow.ma',
       '100000.DnLe5cqewZa9/xO9wxqovg==.99ua2M86I+ubTx6lMDGGeUwx0LKCT5tsJPo0IuXbhbo=', 1
FROM DUAL
WHERE NOT EXISTS (SELECT 1 FROM `Utilisateurs` WHERE `Email` = 'sofia.rossi@demo.stayflow.ma');

INSERT INTO `Clients` (`Id`, `Nom`, `Prenom`, `Telephone`, `Pays`, `PointsFidelite`)
SELECT u.`Id`, 'Rossi', 'Sofia', '+39 340 000 4004', 'Italie', 240
FROM `Utilisateurs` u
WHERE u.`Email` = 'sofia.rossi@demo.stayflow.ma'
  AND NOT EXISTS (SELECT 1 FROM `Clients` c WHERE c.`Id` = u.`Id`);

INSERT INTO `Utilisateurs` (`Id`, `Email`, `MotDePasseHash`, `EstActif`)
SELECT 'c4060005-7b10-4c9a-9a06-000000000005', 'lucas.vandamme@demo.stayflow.ma',
       '100000.uQUlLgFeT+tFgxnGFLywyg==.eDyXufp8Cd3PIt/LkicswCEOopKOnPhAt3HWZr3dsq4=', 1
FROM DUAL
WHERE NOT EXISTS (SELECT 1 FROM `Utilisateurs` WHERE `Email` = 'lucas.vandamme@demo.stayflow.ma');

INSERT INTO `Clients` (`Id`, `Nom`, `Prenom`, `Telephone`, `Pays`, `PointsFidelite`)
SELECT u.`Id`, 'Van Damme', 'Lucas', '+32 470 00 50 05', 'Belgique', 60
FROM `Utilisateurs` u
WHERE u.`Email` = 'lucas.vandamme@demo.stayflow.ma'
  AND NOT EXISTS (SELECT 1 FROM `Clients` c WHERE c.`Id` = u.`Id`);

INSERT INTO `Utilisateurs` (`Id`, `Email`, `MotDePasseHash`, `EstActif`)
SELECT 'c4060006-7b10-4c9a-9a06-000000000006', 'leila.chraibi@demo.stayflow.ma',
       '100000.3oQpvhuoJbCu6NPRlAAlZw==.s5FifJwSFi94q/7h/D/UOOkK2frU22NWedHdCfAR62c=', 1
FROM DUAL
WHERE NOT EXISTS (SELECT 1 FROM `Utilisateurs` WHERE `Email` = 'leila.chraibi@demo.stayflow.ma');

INSERT INTO `Clients` (`Id`, `Nom`, `Prenom`, `Telephone`, `Pays`, `PointsFidelite`)
SELECT u.`Id`, 'Chraibi', 'Leila', '+212 6 63 00 60 06', 'Maroc', 95
FROM `Utilisateurs` u
WHERE u.`Email` = 'leila.chraibi@demo.stayflow.ma'
  AND NOT EXISTS (SELECT 1 FROM `Clients` c WHERE c.`Id` = u.`Id`);

INSERT INTO `Utilisateurs` (`Id`, `Email`, `MotDePasseHash`, `EstActif`)
SELECT 'c4060007-7b10-4c9a-9a06-000000000007', 'thomas.weber@demo.stayflow.ma',
       '100000.0ynzm0yOBnL0HSIEJy5inw==.zG3UEn7tdJz3qa45awJhp4x9HO4G/2jvbWCafIqV6vI=', 1
FROM DUAL
WHERE NOT EXISTS (SELECT 1 FROM `Utilisateurs` WHERE `Email` = 'thomas.weber@demo.stayflow.ma');

INSERT INTO `Clients` (`Id`, `Nom`, `Prenom`, `Telephone`, `Pays`, `PointsFidelite`)
SELECT u.`Id`, 'Weber', 'Thomas', '+41 79 000 70 07', 'Suisse', 15
FROM `Utilisateurs` u
WHERE u.`Email` = 'thomas.weber@demo.stayflow.ma'
  AND NOT EXISTS (SELECT 1 FROM `Clients` c WHERE c.`Id` = u.`Id`);

INSERT INTO `Utilisateurs` (`Id`, `Email`, `MotDePasseHash`, `EstActif`)
SELECT 'c4060008-7b10-4c9a-9a06-000000000008', 'nora.elhassi@demo.stayflow.ma',
       '100000.ct6zjhVNpFYriTHCsKbT9A==.FcyjRlI2RUsmSgMMdSIzkMPw11ihpRldvLe/M4JNsuA=', 1
FROM DUAL
WHERE NOT EXISTS (SELECT 1 FROM `Utilisateurs` WHERE `Email` = 'nora.elhassi@demo.stayflow.ma');

INSERT INTO `Clients` (`Id`, `Nom`, `Prenom`, `Telephone`, `Pays`, `PointsFidelite`)
SELECT u.`Id`, 'El Hassi', 'Nora', '+34 600 00 80 08', 'Espagne', 0
FROM `Utilisateurs` u
WHERE u.`Email` = 'nora.elhassi@demo.stayflow.ma'
  AND NOT EXISTS (SELECT 1 FROM `Clients` c WHERE c.`Id` = u.`Id`);

SET @cli_mehdi  = (SELECT `Id` FROM `Utilisateurs` WHERE `Email` = 'mehdi.alaoui@demo.stayflow.ma' LIMIT 1);
SET @cli_claire = (SELECT `Id` FROM `Utilisateurs` WHERE `Email` = 'claire.moreau@demo.stayflow.ma' LIMIT 1);
SET @cli_omar   = (SELECT `Id` FROM `Utilisateurs` WHERE `Email` = 'omar.berrada@demo.stayflow.ma' LIMIT 1);
SET @cli_sofia  = (SELECT `Id` FROM `Utilisateurs` WHERE `Email` = 'sofia.rossi@demo.stayflow.ma' LIMIT 1);
SET @cli_lucas  = (SELECT `Id` FROM `Utilisateurs` WHERE `Email` = 'lucas.vandamme@demo.stayflow.ma' LIMIT 1);
SET @cli_leila  = (SELECT `Id` FROM `Utilisateurs` WHERE `Email` = 'leila.chraibi@demo.stayflow.ma' LIMIT 1);
SET @cli_thomas = (SELECT `Id` FROM `Utilisateurs` WHERE `Email` = 'thomas.weber@demo.stayflow.ma' LIMIT 1);
SET @cli_nora   = (SELECT `Id` FROM `Utilisateurs` WHERE `Email` = 'nora.elhassi@demo.stayflow.ma' LIMIT 1);

-- =============================================================================
-- 7. RÉSERVATIONS (10 réservations : passées, en cours, demain, futures ; tous les 5 statuts)
-- =============================================================================

-- DM0101 : Séjour passé terminé (Novembre 2026, Chambre 104, payé intégralement en espèces)
INSERT INTO `Reservations` (`Id`, `Reference`, `DateArrivee`, `DateDepart`, `NbPersonnes`, `Statut`, `MontantTotal`, `JetonQr`, `ClientId`, `EmployeId`)
SELECT 'c4070001-7b10-4c9a-9a07-000000000101', 'RES-2026-DM0101',
       '2026-11-18 00:00:00.000000', '2026-11-21 00:00:00.000000', 2, 'Terminee', 300.00,
       'c40700017b104c9a9a07000000000101|RES-2026-DM0101|DEMO_VOUCHER_QR_DM0101',
       @cli_mehdi, @emp_karim
FROM DUAL
WHERE NOT EXISTS (SELECT 1 FROM `Reservations` WHERE `Reference` = 'RES-2026-DM0101');

-- DM0102 : Séjour passé terminé (Fin novembre 2026, Suite Royale 401, payé en 2 règlements)
INSERT INTO `Reservations` (`Id`, `Reference`, `DateArrivee`, `DateDepart`, `NbPersonnes`, `Statut`, `MontantTotal`, `JetonQr`, `ClientId`, `EmployeId`)
SELECT 'c4070002-7b10-4c9a-9a07-000000000102', 'RES-2026-DM0102',
       '2026-11-26 00:00:00.000000', '2026-11-29 00:00:00.000000', 2, 'Terminee', 1134.00,
       'c40700027b104c9a9a07000000000102|RES-2026-DM0102|DEMO_VOUCHER_QR_DM0102',
       @cli_sofia, @emp_salma
FROM DUAL
WHERE NOT EXISTS (SELECT 1 FROM `Reservations` WHERE `Reference` = 'RES-2026-DM0102');

-- DM0103 : Départ effectué ce matin (2026-12-12, Chambre 205 passée en Nettoyage)
INSERT INTO `Reservations` (`Id`, `Reference`, `DateArrivee`, `DateDepart`, `NbPersonnes`, `Statut`, `MontantTotal`, `JetonQr`, `ClientId`, `EmployeId`)
SELECT 'c4070003-7b10-4c9a-9a07-000000000103', 'RES-2026-DM0103',
       '2026-12-09 00:00:00.000000', '2026-12-12 00:00:00.000000', 4, 'Terminee', 651.00,
       'c40700037b104c9a9a07000000000103|RES-2026-DM0103|DEMO_VOUCHER_QR_DM0103',
       @cli_claire, @emp_karim
FROM DUAL
WHERE NOT EXISTS (SELECT 1 FROM `Reservations` WHERE `Reference` = 'RES-2026-DM0103');

-- DM0104 : Réservation annulée (nuits libérées conformément à Reservation.Annuler + acompte remboursé)
INSERT INTO `Reservations` (`Id`, `Reference`, `DateArrivee`, `DateDepart`, `NbPersonnes`, `Statut`, `MontantTotal`, `JetonQr`, `ClientId`, `EmployeId`)
SELECT 'c4070004-7b10-4c9a-9a07-000000000104', 'RES-2026-DM0104',
       '2026-12-04 00:00:00.000000', '2026-12-06 00:00:00.000000', 2, 'Annulee', 230.00,
       '',
       @cli_omar, @emp_ines
FROM DUAL
WHERE NOT EXISTS (SELECT 1 FROM `Reservations` WHERE `Reference` = 'RES-2026-DM0104');

-- DM0105 : Séjour actuellement en cours (CheckIn, Chambre 203 Occupee, solde réglé)
INSERT INTO `Reservations` (`Id`, `Reference`, `DateArrivee`, `DateDepart`, `NbPersonnes`, `Statut`, `MontantTotal`, `JetonQr`, `ClientId`, `EmployeId`)
SELECT 'c4070005-7b10-4c9a-9a07-000000000105', 'RES-2026-DM0105',
       '2026-12-11 00:00:00.000000', '2026-12-15 00:00:00.000000', 2, 'CheckIn', 645.00,
       'c40700057b104c9a9a07000000000105|RES-2026-DM0105|DEMO_VOUCHER_QR_DM0105',
       @cli_lucas, @emp_karim
FROM DUAL
WHERE NOT EXISTS (SELECT 1 FROM `Reservations` WHERE `Reference` = 'RES-2026-DM0105');

-- DM0106 : Séjour actuellement en cours (CheckIn, Suite 302 Occupee, acompte 500 MAD + solde 540 MAD restant)
INSERT INTO `Reservations` (`Id`, `Reference`, `DateArrivee`, `DateDepart`, `NbPersonnes`, `Statut`, `MontantTotal`, `JetonQr`, `ClientId`, `EmployeId`)
SELECT 'c4070006-7b10-4c9a-9a07-000000000106', 'RES-2026-DM0106',
       '2026-12-10 00:00:00.000000', '2026-12-14 00:00:00.000000', 3, 'CheckIn', 1040.00,
       'c40700067b104c9a9a07000000000106|RES-2026-DM0106|DEMO_VOUCHER_QR_DM0106',
       @cli_leila, @emp_ines
FROM DUAL
WHERE NOT EXISTS (SELECT 1 FROM `Reservations` WHERE `Reference` = 'RES-2026-DM0106');

-- DM0107 : Arrivée prévue demain (Confirmee, 2026-12-13 -> 2026-12-16, Chambre 104, acompte 50%)
INSERT INTO `Reservations` (`Id`, `Reference`, `DateArrivee`, `DateDepart`, `NbPersonnes`, `Statut`, `MontantTotal`, `JetonQr`, `ClientId`, `EmployeId`)
SELECT 'c4070007-7b10-4c9a-9a07-000000000107', 'RES-2026-DM0107',
       '2026-12-13 00:00:00.000000', '2026-12-16 00:00:00.000000', 2, 'Confirmee', 300.00,
       'c40700077b104c9a9a07000000000107|RES-2026-DM0107|DEMO_VOUCHER_QR_DM0107',
       @cli_thomas, @emp_karim
FROM DUAL
WHERE NOT EXISTS (SELECT 1 FROM `Reservations` WHERE `Reference` = 'RES-2026-DM0107');

-- DM0108 : Séjour futur confirmé période Fêtes (Suite Royale 401, tarif Haute Saison + Fidélité)
INSERT INTO `Reservations` (`Id`, `Reference`, `DateArrivee`, `DateDepart`, `NbPersonnes`, `Statut`, `MontantTotal`, `JetonQr`, `ClientId`, `EmployeId`)
SELECT 'c4070008-7b10-4c9a-9a07-000000000108', 'RES-2026-DM0108',
       '2026-12-22 00:00:00.000000', '2026-12-26 00:00:00.000000', 4, 'Confirmee', 1890.00,
       'c40700087b104c9a9a07000000000108|RES-2026-DM0108|DEMO_VOUCHER_QR_DM0108',
       @cli_sofia, @emp_salma
FROM DUAL
WHERE NOT EXISTS (SELECT 1 FROM `Reservations` WHERE `Reference` = 'RES-2026-DM0108');

-- DM0109 : Réservation future en attente de confirmation (prête pour tester Confirmer + génération QR HMAC live)
INSERT INTO `Reservations` (`Id`, `Reference`, `DateArrivee`, `DateDepart`, `NbPersonnes`, `Statut`, `MontantTotal`, `JetonQr`, `ClientId`, `EmployeId`)
SELECT 'c4070009-7b10-4c9a-9a07-000000000109', 'RES-2026-DM0109',
       '2026-12-18 00:00:00.000000', '2026-12-21 00:00:00.000000', 4, 'EnAttente', 672.00,
       '',
       @cli_mehdi, NULL
FROM DUAL
WHERE NOT EXISTS (SELECT 1 FROM `Reservations` WHERE `Reference` = 'RES-2026-DM0109');

-- DM0110 : Réservation future janvier 2027 en attente (Suite 301, prête pour Confirmer ou Annuler)
INSERT INTO `Reservations` (`Id`, `Reference`, `DateArrivee`, `DateDepart`, `NbPersonnes`, `Statut`, `MontantTotal`, `JetonQr`, `ClientId`, `EmployeId`)
SELECT 'c4070010-7b10-4c9a-9a07-000000000110', 'RES-2026-DM0110',
       '2027-01-08 00:00:00.000000', '2027-01-11 00:00:00.000000', 2, 'EnAttente', 780.00,
       '',
       @cli_nora, NULL
FROM DUAL
WHERE NOT EXISTS (SELECT 1 FROM `Reservations` WHERE `Reference` = 'RES-2026-DM0110');

SET @res_dm0101 = (SELECT `Id` FROM `Reservations` WHERE `Reference` = 'RES-2026-DM0101' LIMIT 1);
SET @res_dm0102 = (SELECT `Id` FROM `Reservations` WHERE `Reference` = 'RES-2026-DM0102' LIMIT 1);
SET @res_dm0103 = (SELECT `Id` FROM `Reservations` WHERE `Reference` = 'RES-2026-DM0103' LIMIT 1);
SET @res_dm0104 = (SELECT `Id` FROM `Reservations` WHERE `Reference` = 'RES-2026-DM0104' LIMIT 1);
SET @res_dm0105 = (SELECT `Id` FROM `Reservations` WHERE `Reference` = 'RES-2026-DM0105' LIMIT 1);
SET @res_dm0106 = (SELECT `Id` FROM `Reservations` WHERE `Reference` = 'RES-2026-DM0106' LIMIT 1);
SET @res_dm0107 = (SELECT `Id` FROM `Reservations` WHERE `Reference` = 'RES-2026-DM0107' LIMIT 1);
SET @res_dm0108 = (SELECT `Id` FROM `Reservations` WHERE `Reference` = 'RES-2026-DM0108' LIMIT 1);
SET @res_dm0109 = (SELECT `Id` FROM `Reservations` WHERE `Reference` = 'RES-2026-DM0109' LIMIT 1);
SET @res_dm0110 = (SELECT `Id` FROM `Reservations` WHERE `Reference` = 'RES-2026-DM0110' LIMIT 1);

-- =============================================================================
-- 8. INVENTAIRE NUITS CHAMBRES (couvre Reservee, Libre après annulation, et Bloquee maintenance)
--    Respecte strictement l'unicité (ChambreId, Date) normalisée à minuit.
-- =============================================================================

-- DM0101 (Chambre 104 : 18, 19, 20 nov 2026)
INSERT INTO `NuitsChambre` (`Id`, `Date`, `Etat`, `PrixApplique`, `ChambreId`, `ReservationId`)
SELECT 'c4080001-7b10-4c9a-9a08-000000000001', '2026-11-18 00:00:00.000000', 'Reservee', 100.00, @chambre_104, @res_dm0101
FROM DUAL WHERE NOT EXISTS (SELECT 1 FROM `NuitsChambre` WHERE `ChambreId` = @chambre_104 AND `Date` = '2026-11-18 00:00:00.000000');
INSERT INTO `NuitsChambre` (`Id`, `Date`, `Etat`, `PrixApplique`, `ChambreId`, `ReservationId`)
SELECT 'c4080002-7b10-4c9a-9a08-000000000002', '2026-11-19 00:00:00.000000', 'Reservee', 100.00, @chambre_104, @res_dm0101
FROM DUAL WHERE NOT EXISTS (SELECT 1 FROM `NuitsChambre` WHERE `ChambreId` = @chambre_104 AND `Date` = '2026-11-19 00:00:00.000000');
INSERT INTO `NuitsChambre` (`Id`, `Date`, `Etat`, `PrixApplique`, `ChambreId`, `ReservationId`)
SELECT 'c4080003-7b10-4c9a-9a08-000000000003', '2026-11-20 00:00:00.000000', 'Reservee', 100.00, @chambre_104, @res_dm0101
FROM DUAL WHERE NOT EXISTS (SELECT 1 FROM `NuitsChambre` WHERE `ChambreId` = @chambre_104 AND `Date` = '2026-11-20 00:00:00.000000');

-- DM0102 (Chambre 401 : 26, 27, 28 nov 2026)
INSERT INTO `NuitsChambre` (`Id`, `Date`, `Etat`, `PrixApplique`, `ChambreId`, `ReservationId`)
SELECT 'c4080004-7b10-4c9a-9a08-000000000004', '2026-11-26 00:00:00.000000', 'Reservee', 378.00, @chambre_401, @res_dm0102
FROM DUAL WHERE NOT EXISTS (SELECT 1 FROM `NuitsChambre` WHERE `ChambreId` = @chambre_401 AND `Date` = '2026-11-26 00:00:00.000000');
INSERT INTO `NuitsChambre` (`Id`, `Date`, `Etat`, `PrixApplique`, `ChambreId`, `ReservationId`)
SELECT 'c4080005-7b10-4c9a-9a08-000000000005', '2026-11-27 00:00:00.000000', 'Reservee', 378.00, @chambre_401, @res_dm0102
FROM DUAL WHERE NOT EXISTS (SELECT 1 FROM `NuitsChambre` WHERE `ChambreId` = @chambre_401 AND `Date` = '2026-11-27 00:00:00.000000');
INSERT INTO `NuitsChambre` (`Id`, `Date`, `Etat`, `PrixApplique`, `ChambreId`, `ReservationId`)
SELECT 'c4080006-7b10-4c9a-9a08-000000000006', '2026-11-28 00:00:00.000000', 'Reservee', 378.00, @chambre_401, @res_dm0102
FROM DUAL WHERE NOT EXISTS (SELECT 1 FROM `NuitsChambre` WHERE `ChambreId` = @chambre_401 AND `Date` = '2026-11-28 00:00:00.000000');

-- DM0103 (Chambre 205 : 09, 10, 11 déc 2026 -> 210 + 210 + 231 = 651 MAD)
INSERT INTO `NuitsChambre` (`Id`, `Date`, `Etat`, `PrixApplique`, `ChambreId`, `ReservationId`)
SELECT 'c4080007-7b10-4c9a-9a08-000000000007', '2026-12-09 00:00:00.000000', 'Reservee', 210.00, @chambre_205, @res_dm0103
FROM DUAL WHERE NOT EXISTS (SELECT 1 FROM `NuitsChambre` WHERE `ChambreId` = @chambre_205 AND `Date` = '2026-12-09 00:00:00.000000');
INSERT INTO `NuitsChambre` (`Id`, `Date`, `Etat`, `PrixApplique`, `ChambreId`, `ReservationId`)
SELECT 'c4080008-7b10-4c9a-9a08-000000000008', '2026-12-10 00:00:00.000000', 'Reservee', 210.00, @chambre_205, @res_dm0103
FROM DUAL WHERE NOT EXISTS (SELECT 1 FROM `NuitsChambre` WHERE `ChambreId` = @chambre_205 AND `Date` = '2026-12-10 00:00:00.000000');
INSERT INTO `NuitsChambre` (`Id`, `Date`, `Etat`, `PrixApplique`, `ChambreId`, `ReservationId`)
SELECT 'c4080009-7b10-4c9a-9a08-000000000009', '2026-12-11 00:00:00.000000', 'Reservee', 231.00, @chambre_205, @res_dm0103
FROM DUAL WHERE NOT EXISTS (SELECT 1 FROM `NuitsChambre` WHERE `ChambreId` = @chambre_205 AND `Date` = '2026-12-11 00:00:00.000000');

-- Nuits libérées suite à l'annulation de DM0104 (Chambre 104 : 04, 05 déc 2026, Etat = Libre, ReservationId = NULL)
INSERT INTO `NuitsChambre` (`Id`, `Date`, `Etat`, `PrixApplique`, `ChambreId`, `ReservationId`)
SELECT 'c4080010-7b10-4c9a-9a08-000000000010', '2026-12-04 00:00:00.000000', 'Libre', 115.00, @chambre_104, NULL
FROM DUAL WHERE NOT EXISTS (SELECT 1 FROM `NuitsChambre` WHERE `ChambreId` = @chambre_104 AND `Date` = '2026-12-04 00:00:00.000000');
INSERT INTO `NuitsChambre` (`Id`, `Date`, `Etat`, `PrixApplique`, `ChambreId`, `ReservationId`)
SELECT 'c4080011-7b10-4c9a-9a08-000000000011', '2026-12-05 00:00:00.000000', 'Libre', 115.00, @chambre_104, NULL
FROM DUAL WHERE NOT EXISTS (SELECT 1 FROM `NuitsChambre` WHERE `ChambreId` = @chambre_104 AND `Date` = '2026-12-05 00:00:00.000000');

-- DM0105 (Chambre 203 en CheckIn : 11, 12, 13, 14 déc 2026 -> 172.50 + 172.50 + 150 + 150 = 645 MAD)
INSERT INTO `NuitsChambre` (`Id`, `Date`, `Etat`, `PrixApplique`, `ChambreId`, `ReservationId`)
SELECT 'c4080012-7b10-4c9a-9a08-000000000012', '2026-12-11 00:00:00.000000', 'Reservee', 172.50, @chambre_203, @res_dm0105
FROM DUAL WHERE NOT EXISTS (SELECT 1 FROM `NuitsChambre` WHERE `ChambreId` = @chambre_203 AND `Date` = '2026-12-11 00:00:00.000000');
INSERT INTO `NuitsChambre` (`Id`, `Date`, `Etat`, `PrixApplique`, `ChambreId`, `ReservationId`)
SELECT 'c4080013-7b10-4c9a-9a08-000000000013', '2026-12-12 00:00:00.000000', 'Reservee', 172.50, @chambre_203, @res_dm0105
FROM DUAL WHERE NOT EXISTS (SELECT 1 FROM `NuitsChambre` WHERE `ChambreId` = @chambre_203 AND `Date` = '2026-12-12 00:00:00.000000');
INSERT INTO `NuitsChambre` (`Id`, `Date`, `Etat`, `PrixApplique`, `ChambreId`, `ReservationId`)
SELECT 'c4080014-7b10-4c9a-9a08-000000000014', '2026-12-13 00:00:00.000000', 'Reservee', 150.00, @chambre_203, @res_dm0105
FROM DUAL WHERE NOT EXISTS (SELECT 1 FROM `NuitsChambre` WHERE `ChambreId` = @chambre_203 AND `Date` = '2026-12-13 00:00:00.000000');
INSERT INTO `NuitsChambre` (`Id`, `Date`, `Etat`, `PrixApplique`, `ChambreId`, `ReservationId`)
SELECT 'c4080015-7b10-4c9a-9a08-000000000015', '2026-12-14 00:00:00.000000', 'Reservee', 150.00, @chambre_203, @res_dm0105
FROM DUAL WHERE NOT EXISTS (SELECT 1 FROM `NuitsChambre` WHERE `ChambreId` = @chambre_203 AND `Date` = '2026-12-14 00:00:00.000000');

-- DM0106 (Chambre 302 en CheckIn : 10, 11, 12, 13 déc 2026 -> 4 * 260 = 1040 MAD)
INSERT INTO `NuitsChambre` (`Id`, `Date`, `Etat`, `PrixApplique`, `ChambreId`, `ReservationId`)
SELECT 'c4080016-7b10-4c9a-9a08-000000000016', '2026-12-10 00:00:00.000000', 'Reservee', 260.00, @chambre_302, @res_dm0106
FROM DUAL WHERE NOT EXISTS (SELECT 1 FROM `NuitsChambre` WHERE `ChambreId` = @chambre_302 AND `Date` = '2026-12-10 00:00:00.000000');
INSERT INTO `NuitsChambre` (`Id`, `Date`, `Etat`, `PrixApplique`, `ChambreId`, `ReservationId`)
SELECT 'c4080017-7b10-4c9a-9a08-000000000017', '2026-12-11 00:00:00.000000', 'Reservee', 260.00, @chambre_302, @res_dm0106
FROM DUAL WHERE NOT EXISTS (SELECT 1 FROM `NuitsChambre` WHERE `ChambreId` = @chambre_302 AND `Date` = '2026-12-11 00:00:00.000000');
INSERT INTO `NuitsChambre` (`Id`, `Date`, `Etat`, `PrixApplique`, `ChambreId`, `ReservationId`)
SELECT 'c4080018-7b10-4c9a-9a08-000000000018', '2026-12-12 00:00:00.000000', 'Reservee', 260.00, @chambre_302, @res_dm0106
FROM DUAL WHERE NOT EXISTS (SELECT 1 FROM `NuitsChambre` WHERE `ChambreId` = @chambre_302 AND `Date` = '2026-12-12 00:00:00.000000');
INSERT INTO `NuitsChambre` (`Id`, `Date`, `Etat`, `PrixApplique`, `ChambreId`, `ReservationId`)
SELECT 'c4080019-7b10-4c9a-9a08-000000000019', '2026-12-13 00:00:00.000000', 'Reservee', 260.00, @chambre_302, @res_dm0106
FROM DUAL WHERE NOT EXISTS (SELECT 1 FROM `NuitsChambre` WHERE `ChambreId` = @chambre_302 AND `Date` = '2026-12-13 00:00:00.000000');

-- DM0107 (Chambre 104 arrivée demain : 13, 14, 15 déc 2026 -> 3 * 100 = 300 MAD)
INSERT INTO `NuitsChambre` (`Id`, `Date`, `Etat`, `PrixApplique`, `ChambreId`, `ReservationId`)
SELECT 'c4080020-7b10-4c9a-9a08-000000000020', '2026-12-13 00:00:00.000000', 'Reservee', 100.00, @chambre_104, @res_dm0107
FROM DUAL WHERE NOT EXISTS (SELECT 1 FROM `NuitsChambre` WHERE `ChambreId` = @chambre_104 AND `Date` = '2026-12-13 00:00:00.000000');
INSERT INTO `NuitsChambre` (`Id`, `Date`, `Etat`, `PrixApplique`, `ChambreId`, `ReservationId`)
SELECT 'c4080021-7b10-4c9a-9a08-000000000021', '2026-12-14 00:00:00.000000', 'Reservee', 100.00, @chambre_104, @res_dm0107
FROM DUAL WHERE NOT EXISTS (SELECT 1 FROM `NuitsChambre` WHERE `ChambreId` = @chambre_104 AND `Date` = '2026-12-14 00:00:00.000000');
INSERT INTO `NuitsChambre` (`Id`, `Date`, `Etat`, `PrixApplique`, `ChambreId`, `ReservationId`)
SELECT 'c4080022-7b10-4c9a-9a08-000000000022', '2026-12-15 00:00:00.000000', 'Reservee', 100.00, @chambre_104, @res_dm0107
FROM DUAL WHERE NOT EXISTS (SELECT 1 FROM `NuitsChambre` WHERE `ChambreId` = @chambre_104 AND `Date` = '2026-12-15 00:00:00.000000');

-- DM0108 (Chambre 401 Fêtes : 22, 23, 24, 25 déc 2026 -> 4 * 472.50 = 1890 MAD)
INSERT INTO `NuitsChambre` (`Id`, `Date`, `Etat`, `PrixApplique`, `ChambreId`, `ReservationId`)
SELECT 'c4080023-7b10-4c9a-9a08-000000000023', '2026-12-22 00:00:00.000000', 'Reservee', 472.50, @chambre_401, @res_dm0108
FROM DUAL WHERE NOT EXISTS (SELECT 1 FROM `NuitsChambre` WHERE `ChambreId` = @chambre_401 AND `Date` = '2026-12-22 00:00:00.000000');
INSERT INTO `NuitsChambre` (`Id`, `Date`, `Etat`, `PrixApplique`, `ChambreId`, `ReservationId`)
SELECT 'c4080024-7b10-4c9a-9a08-000000000024', '2026-12-23 00:00:00.000000', 'Reservee', 472.50, @chambre_401, @res_dm0108
FROM DUAL WHERE NOT EXISTS (SELECT 1 FROM `NuitsChambre` WHERE `ChambreId` = @chambre_401 AND `Date` = '2026-12-23 00:00:00.000000');
INSERT INTO `NuitsChambre` (`Id`, `Date`, `Etat`, `PrixApplique`, `ChambreId`, `ReservationId`)
SELECT 'c4080025-7b10-4c9a-9a08-000000000025', '2026-12-24 00:00:00.000000', 'Reservee', 472.50, @chambre_401, @res_dm0108
FROM DUAL WHERE NOT EXISTS (SELECT 1 FROM `NuitsChambre` WHERE `ChambreId` = @chambre_401 AND `Date` = '2026-12-24 00:00:00.000000');
INSERT INTO `NuitsChambre` (`Id`, `Date`, `Etat`, `PrixApplique`, `ChambreId`, `ReservationId`)
SELECT 'c4080026-7b10-4c9a-9a08-000000000026', '2026-12-25 00:00:00.000000', 'Reservee', 472.50, @chambre_401, @res_dm0108
FROM DUAL WHERE NOT EXISTS (SELECT 1 FROM `NuitsChambre` WHERE `ChambreId` = @chambre_401 AND `Date` = '2026-12-25 00:00:00.000000');

-- DM0109 (Chambre 204 EnAttente : 18, 19, 20 déc 2026 -> 231 + 231 + 210 = 672 MAD)
INSERT INTO `NuitsChambre` (`Id`, `Date`, `Etat`, `PrixApplique`, `ChambreId`, `ReservationId`)
SELECT 'c4080027-7b10-4c9a-9a08-000000000027', '2026-12-18 00:00:00.000000', 'Reservee', 231.00, @chambre_204, @res_dm0109
FROM DUAL WHERE NOT EXISTS (SELECT 1 FROM `NuitsChambre` WHERE `ChambreId` = @chambre_204 AND `Date` = '2026-12-18 00:00:00.000000');
INSERT INTO `NuitsChambre` (`Id`, `Date`, `Etat`, `PrixApplique`, `ChambreId`, `ReservationId`)
SELECT 'c4080028-7b10-4c9a-9a08-000000000028', '2026-12-19 00:00:00.000000', 'Reservee', 231.00, @chambre_204, @res_dm0109
FROM DUAL WHERE NOT EXISTS (SELECT 1 FROM `NuitsChambre` WHERE `ChambreId` = @chambre_204 AND `Date` = '2026-12-19 00:00:00.000000');
INSERT INTO `NuitsChambre` (`Id`, `Date`, `Etat`, `PrixApplique`, `ChambreId`, `ReservationId`)
SELECT 'c4080029-7b10-4c9a-9a08-000000000029', '2026-12-20 00:00:00.000000', 'Reservee', 210.00, @chambre_204, @res_dm0109
FROM DUAL WHERE NOT EXISTS (SELECT 1 FROM `NuitsChambre` WHERE `ChambreId` = @chambre_204 AND `Date` = '2026-12-20 00:00:00.000000');

-- DM0110 (Chambre 301 EnAttente : 08, 09, 10 jan 2027 -> 3 * 260 = 780 MAD)
INSERT INTO `NuitsChambre` (`Id`, `Date`, `Etat`, `PrixApplique`, `ChambreId`, `ReservationId`)
SELECT 'c4080030-7b10-4c9a-9a08-000000000030', '2027-01-08 00:00:00.000000', 'Reservee', 260.00, @chambre_301, @res_dm0110
FROM DUAL WHERE NOT EXISTS (SELECT 1 FROM `NuitsChambre` WHERE `ChambreId` = @chambre_301 AND `Date` = '2027-01-08 00:00:00.000000');
INSERT INTO `NuitsChambre` (`Id`, `Date`, `Etat`, `PrixApplique`, `ChambreId`, `ReservationId`)
SELECT 'c4080031-7b10-4c9a-9a08-000000000031', '2027-01-09 00:00:00.000000', 'Reservee', 260.00, @chambre_301, @res_dm0110
FROM DUAL WHERE NOT EXISTS (SELECT 1 FROM `NuitsChambre` WHERE `ChambreId` = @chambre_301 AND `Date` = '2027-01-09 00:00:00.000000');
INSERT INTO `NuitsChambre` (`Id`, `Date`, `Etat`, `PrixApplique`, `ChambreId`, `ReservationId`)
SELECT 'c4080032-7b10-4c9a-9a08-000000000032', '2027-01-10 00:00:00.000000', 'Reservee', 260.00, @chambre_301, @res_dm0110
FROM DUAL WHERE NOT EXISTS (SELECT 1 FROM `NuitsChambre` WHERE `ChambreId` = @chambre_301 AND `Date` = '2027-01-10 00:00:00.000000');

-- Nuits bloquées pour maintenance (visible directement sur la grille /staff/planning)
INSERT INTO `NuitsChambre` (`Id`, `Date`, `Etat`, `PrixApplique`, `ChambreId`, `ReservationId`)
SELECT 'c4080033-7b10-4c9a-9a08-000000000033', '2026-12-12 00:00:00.000000', 'Bloquee', 0.00, @chambre_105, NULL
FROM DUAL WHERE NOT EXISTS (SELECT 1 FROM `NuitsChambre` WHERE `ChambreId` = @chambre_105 AND `Date` = '2026-12-12 00:00:00.000000');
INSERT INTO `NuitsChambre` (`Id`, `Date`, `Etat`, `PrixApplique`, `ChambreId`, `ReservationId`)
SELECT 'c4080034-7b10-4c9a-9a08-000000000034', '2026-12-13 00:00:00.000000', 'Bloquee', 0.00, @chambre_105, NULL
FROM DUAL WHERE NOT EXISTS (SELECT 1 FROM `NuitsChambre` WHERE `ChambreId` = @chambre_105 AND `Date` = '2026-12-13 00:00:00.000000');
INSERT INTO `NuitsChambre` (`Id`, `Date`, `Etat`, `PrixApplique`, `ChambreId`, `ReservationId`)
SELECT 'c4080035-7b10-4c9a-9a08-000000000035', '2026-12-14 00:00:00.000000', 'Bloquee', 0.00, @chambre_105, NULL
FROM DUAL WHERE NOT EXISTS (SELECT 1 FROM `NuitsChambre` WHERE `ChambreId` = @chambre_105 AND `Date` = '2026-12-14 00:00:00.000000');
INSERT INTO `NuitsChambre` (`Id`, `Date`, `Etat`, `PrixApplique`, `ChambreId`, `ReservationId`)
SELECT 'c4080036-7b10-4c9a-9a08-000000000036', '2026-12-16 00:00:00.000000', 'Bloquee', 0.00, @chambre_402, NULL
FROM DUAL WHERE NOT EXISTS (SELECT 1 FROM `NuitsChambre` WHERE `ChambreId` = @chambre_402 AND `Date` = '2026-12-16 00:00:00.000000');
INSERT INTO `NuitsChambre` (`Id`, `Date`, `Etat`, `PrixApplique`, `ChambreId`, `ReservationId`)
SELECT 'c4080037-7b10-4c9a-9a08-000000000037', '2026-12-17 00:00:00.000000', 'Bloquee', 0.00, @chambre_402, NULL
FROM DUAL WHERE NOT EXISTS (SELECT 1 FROM `NuitsChambre` WHERE `ChambreId` = @chambre_402 AND `Date` = '2026-12-17 00:00:00.000000');

-- =============================================================================
-- 9. PAIEMENTS (couvre Especes / Carte / Virement et Valide / EnAttente / Rembourse)
-- =============================================================================

INSERT INTO `Paiements` (`Id`, `Montant`, `ModePaiement`, `Statut`, `DatePaiement`, `ReservationId`)
SELECT 'c4090001-7b10-4c9a-9a09-000000000001', 300.00, 'Especes', 'Valide', '2026-11-18 15:10:00.000000', @res_dm0101
FROM DUAL WHERE NOT EXISTS (SELECT 1 FROM `Paiements` WHERE `Id` = 'c4090001-7b10-4c9a-9a09-000000000001');

INSERT INTO `Paiements` (`Id`, `Montant`, `ModePaiement`, `Statut`, `DatePaiement`, `ReservationId`)
SELECT 'c4090002-7b10-4c9a-9a09-000000000002', 500.00, 'Virement', 'Valide', '2026-11-15 10:30:00.000000', @res_dm0102
FROM DUAL WHERE NOT EXISTS (SELECT 1 FROM `Paiements` WHERE `Id` = 'c4090002-7b10-4c9a-9a09-000000000002');

INSERT INTO `Paiements` (`Id`, `Montant`, `ModePaiement`, `Statut`, `DatePaiement`, `ReservationId`)
SELECT 'c4090003-7b10-4c9a-9a09-000000000003', 634.00, 'Carte', 'Valide', '2026-11-26 14:20:00.000000', @res_dm0102
FROM DUAL WHERE NOT EXISTS (SELECT 1 FROM `Paiements` WHERE `Id` = 'c4090003-7b10-4c9a-9a09-000000000003');

INSERT INTO `Paiements` (`Id`, `Montant`, `ModePaiement`, `Statut`, `DatePaiement`, `ReservationId`)
SELECT 'c4090004-7b10-4c9a-9a09-000000000004', 651.00, 'Carte', 'Valide', '2026-12-09 16:00:00.000000', @res_dm0103
FROM DUAL WHERE NOT EXISTS (SELECT 1 FROM `Paiements` WHERE `Id` = 'c4090004-7b10-4c9a-9a09-000000000004');

INSERT INTO `Paiements` (`Id`, `Montant`, `ModePaiement`, `Statut`, `DatePaiement`, `ReservationId`)
SELECT 'c4090005-7b10-4c9a-9a09-000000000005', 115.00, 'Carte', 'Rembourse', '2026-11-28 11:15:00.000000', @res_dm0104
FROM DUAL WHERE NOT EXISTS (SELECT 1 FROM `Paiements` WHERE `Id` = 'c4090005-7b10-4c9a-9a09-000000000005');

INSERT INTO `Paiements` (`Id`, `Montant`, `ModePaiement`, `Statut`, `DatePaiement`, `ReservationId`)
SELECT 'c4090006-7b10-4c9a-9a09-000000000006', 645.00, 'Carte', 'Valide', '2026-12-11 15:45:00.000000', @res_dm0105
FROM DUAL WHERE NOT EXISTS (SELECT 1 FROM `Paiements` WHERE `Id` = 'c4090006-7b10-4c9a-9a09-000000000006');

INSERT INTO `Paiements` (`Id`, `Montant`, `ModePaiement`, `Statut`, `DatePaiement`, `ReservationId`)
SELECT 'c4090007-7b10-4c9a-9a09-000000000007', 500.00, 'Especes', 'Valide', '2026-12-10 14:30:00.000000', @res_dm0106
FROM DUAL WHERE NOT EXISTS (SELECT 1 FROM `Paiements` WHERE `Id` = 'c4090007-7b10-4c9a-9a09-000000000007');

INSERT INTO `Paiements` (`Id`, `Montant`, `ModePaiement`, `Statut`, `DatePaiement`, `ReservationId`)
SELECT 'c4090008-7b10-4c9a-9a09-000000000008', 540.00, 'Virement', 'EnAttente', '2026-12-12 09:15:00.000000', @res_dm0106
FROM DUAL WHERE NOT EXISTS (SELECT 1 FROM `Paiements` WHERE `Id` = 'c4090008-7b10-4c9a-9a09-000000000008');

INSERT INTO `Paiements` (`Id`, `Montant`, `ModePaiement`, `Statut`, `DatePaiement`, `ReservationId`)
SELECT 'c4090009-7b10-4c9a-9a09-000000000009', 150.00, 'Virement', 'Valide', '2026-12-08 17:00:00.000000', @res_dm0107
FROM DUAL WHERE NOT EXISTS (SELECT 1 FROM `Paiements` WHERE `Id` = 'c4090009-7b10-4c9a-9a09-000000000009');

INSERT INTO `Paiements` (`Id`, `Montant`, `ModePaiement`, `Statut`, `DatePaiement`, `ReservationId`)
SELECT 'c4090010-7b10-4c9a-9a09-000000000010', 945.00, 'Carte', 'Valide', '2026-12-05 12:00:00.000000', @res_dm0108
FROM DUAL WHERE NOT EXISTS (SELECT 1 FROM `Paiements` WHERE `Id` = 'c4090010-7b10-4c9a-9a09-000000000010');

-- =============================================================================
-- 10. ALERTES MÉTIER (couvre Info / Avertissement / Critique et lues / non lues)
-- =============================================================================

INSERT INTO `Alertes` (`Id`, `Type`, `Message`, `Severite`, `EstLue`, `DateCreation`, `ReservationId`)
SELECT 'c40a0001-7b10-4c9a-9a0a-000000000001', 'ChambreANettoyer',
       'La chambre 205 doit être nettoyée suite au départ (RES-2026-DM0103).',
       'Avertissement', 0, '2026-12-12 10:30:00.000000', @res_dm0103
FROM DUAL WHERE NOT EXISTS (SELECT 1 FROM `Alertes` WHERE `Id` = 'c40a0001-7b10-4c9a-9a0a-000000000001');

INSERT INTO `Alertes` (`Id`, `Type`, `Message`, `Severite`, `EstLue`, `DateCreation`, `ReservationId`)
SELECT 'c40a0002-7b10-4c9a-9a0a-000000000002', 'ImpayeEnRetard',
       'Impayé de 540,00 sur la réservation RES-2026-DM0106 (virement bancaire en attente de validation).',
       'Critique', 0, '2026-12-12 11:00:00.000000', @res_dm0106
FROM DUAL WHERE NOT EXISTS (SELECT 1 FROM `Alertes` WHERE `Id` = 'c40a0002-7b10-4c9a-9a0a-000000000002');

INSERT INTO `Alertes` (`Id`, `Type`, `Message`, `Severite`, `EstLue`, `DateCreation`, `ReservationId`)
SELECT 'c40a0003-7b10-4c9a-9a0a-000000000003', 'ArriveeDemain',
       'Arrivée prévue demain pour la réservation RES-2026-DM0107 (chambre 104).',
       'Info', 0, '2026-12-12 08:00:00.000000', @res_dm0107
FROM DUAL WHERE NOT EXISTS (SELECT 1 FROM `Alertes` WHERE `Id` = 'c40a0003-7b10-4c9a-9a0a-000000000003');

INSERT INTO `Alertes` (`Id`, `Type`, `Message`, `Severite`, `EstLue`, `DateCreation`, `ReservationId`)
SELECT 'c40a0004-7b10-4c9a-9a0a-000000000004', 'ArriveeDemain',
       'Arrivée préparée et traitée pour la réservation RES-2026-DM0105 (chambre 203).',
       'Info', 1, '2026-12-10 08:00:00.000000', @res_dm0105
FROM DUAL WHERE NOT EXISTS (SELECT 1 FROM `Alertes` WHERE `Id` = 'c40a0004-7b10-4c9a-9a0a-000000000004');

-- =============================================================================
-- 11. BOÎTE D'ENVOI D'EMAILS (couvre Envoye, EnAttente, Echec avec DateEnvoi NULL si non envoyé)
-- =============================================================================

INSERT INTO `EmailOutbox` (`Id`, `Destinataire`, `Sujet`, `Corps`, `Statut`, `Tentatives`, `DateEnvoi`, `ReservationId`)
SELECT 'c40b0001-7b10-4c9a-9a0b-000000000001', 'sofia.rossi@demo.stayflow.ma',
       'Confirmation de réservation RES-2026-DM0108',
       'Bonjour Sofia, votre réservation RES-2026-DM0108 à Maison Étoile (du 22/12/2026 au 26/12/2026) est confirmée.',
       'Envoye', 0, '2026-12-05 12:01:15.000000', @res_dm0108
FROM DUAL WHERE NOT EXISTS (SELECT 1 FROM `EmailOutbox` WHERE `Id` = 'c40b0001-7b10-4c9a-9a0b-000000000001');

INSERT INTO `EmailOutbox` (`Id`, `Destinataire`, `Sujet`, `Corps`, `Statut`, `Tentatives`, `DateEnvoi`, `ReservationId`)
SELECT 'c40b0002-7b10-4c9a-9a0b-000000000002', 'omar.berrada@demo.stayflow.ma',
       'Annulation de réservation RES-2026-DM0104',
       'Bonjour Omar, votre réservation RES-2026-DM0104 a bien été annulée et votre acompte a été remboursé.',
       'Envoye', 0, '2026-11-28 11:16:05.000000', @res_dm0104
FROM DUAL WHERE NOT EXISTS (SELECT 1 FROM `EmailOutbox` WHERE `Id` = 'c40b0002-7b10-4c9a-9a0b-000000000002');

INSERT INTO `EmailOutbox` (`Id`, `Destinataire`, `Sujet`, `Corps`, `Statut`, `Tentatives`, `DateEnvoi`, `ReservationId`)
SELECT 'c40b0003-7b10-4c9a-9a0b-000000000003', 'thomas.weber@demo.stayflow.ma',
       'Confirmation de réservation RES-2026-DM0107',
       'Bonjour Thomas, nous vous attendons demain à Maison Étoile pour votre réservation RES-2026-DM0107.',
       'EnAttente', 0, NULL, @res_dm0107
FROM DUAL WHERE NOT EXISTS (SELECT 1 FROM `EmailOutbox` WHERE `Id` = 'c40b0003-7b10-4c9a-9a0b-000000000003');

INSERT INTO `EmailOutbox` (`Id`, `Destinataire`, `Sujet`, `Corps`, `Statut`, `Tentatives`, `DateEnvoi`, `ReservationId`)
SELECT 'c40b0004-7b10-4c9a-9a0b-000000000004', 'nora.elhassi@demo.stayflow.ma',
       'Accusé de réception de demande RES-2026-DM0110',
       'Bonjour Nora, votre demande de séjour RES-2026-DM0110 (du 08/01/2027 au 11/01/2027) est bien enregistrée.',
       'EnAttente', 0, NULL, @res_dm0110
FROM DUAL WHERE NOT EXISTS (SELECT 1 FROM `EmailOutbox` WHERE `Id` = 'c40b0004-7b10-4c9a-9a0b-000000000004');

INSERT INTO `EmailOutbox` (`Id`, `Destinataire`, `Sujet`, `Corps`, `Statut`, `Tentatives`, `DateEnvoi`, `ReservationId`)
SELECT 'c40b0005-7b10-4c9a-9a0b-000000000005', 'leila.chraibi@demo.stayflow.ma',
       'Rappel de solde en attente RES-2026-DM0106',
       'Bonjour Leila, votre virement de 540,00 MAD pour la réservation RES-2026-DM0106 est en attente de confirmation bancaire.',
       'Echec', 2, NULL, @res_dm0106
FROM DUAL WHERE NOT EXISTS (SELECT 1 FROM `EmailOutbox` WHERE `Id` = 'c40b0005-7b10-4c9a-9a0b-000000000005');

COMMIT;
