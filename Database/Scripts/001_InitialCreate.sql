-- Exported schema equivalent to EF Core migration 20261121194416_InitialCreate
-- Target: MySQL 8+ (utf8mb4, char(36) ascii_general_ci GUIDs)

CREATE TABLE IF NOT EXISTS `TypesChambre` (
    `Id` char(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
    `Nom` varchar(100) CHARACTER SET utf8mb4 NOT NULL,
    `Description` varchar(1000) CHARACTER SET utf8mb4 NOT NULL,
    `Capacite` int NOT NULL,
    `PrixBase` decimal(18,2) NOT NULL,
    `Equipements` varchar(1000) CHARACTER SET utf8mb4 NOT NULL,
    CONSTRAINT `PK_TypesChambre` PRIMARY KEY (`Id`)
) CHARACTER SET=utf8mb4;

CREATE TABLE IF NOT EXISTS `Utilisateurs` (
    `Id` char(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
    `Email` varchar(256) CHARACTER SET utf8mb4 NOT NULL,
    `MotDePasseHash` longtext CHARACTER SET utf8mb4 NOT NULL,
    `EstActif` tinyint(1) NOT NULL,
    CONSTRAINT `PK_Utilisateurs` PRIMARY KEY (`Id`),
    UNIQUE INDEX `IX_Utilisateurs_Email` (`Email`)
) CHARACTER SET=utf8mb4;

CREATE TABLE IF NOT EXISTS `Chambres` (
    `Id` char(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
    `Numero` varchar(10) CHARACTER SET utf8mb4 NOT NULL,
    `Etage` int NOT NULL,
    `Statut` longtext CHARACTER SET utf8mb4 NOT NULL,
    `TypeChambreId` char(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
    CONSTRAINT `PK_Chambres` PRIMARY KEY (`Id`),
    UNIQUE INDEX `IX_Chambres_Numero` (`Numero`),
    INDEX `IX_Chambres_TypeChambreId` (`TypeChambreId`),
    CONSTRAINT `FK_Chambres_TypesChambre_TypeChambreId`
        FOREIGN KEY (`TypeChambreId`) REFERENCES `TypesChambre` (`Id`) ON DELETE RESTRICT
) CHARACTER SET=utf8mb4;

CREATE TABLE IF NOT EXISTS `ImagesChambre` (
    `Id` char(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
    `Url` varchar(500) CHARACTER SET utf8mb4 NOT NULL,
    `Ordre` int NOT NULL,
    `TypeChambreId` char(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
    CONSTRAINT `PK_ImagesChambre` PRIMARY KEY (`Id`),
    INDEX `IX_ImagesChambre_TypeChambreId` (`TypeChambreId`),
    CONSTRAINT `FK_ImagesChambre_TypesChambre_TypeChambreId`
        FOREIGN KEY (`TypeChambreId`) REFERENCES `TypesChambre` (`Id`) ON DELETE CASCADE
) CHARACTER SET=utf8mb4;

CREATE TABLE IF NOT EXISTS `ReglesTarifaires` (
    `Id` char(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
    `Nom` varchar(100) CHARACTER SET utf8mb4 NOT NULL,
    `Type` longtext CHARACTER SET utf8mb4 NOT NULL,
    `Coefficient` decimal(8,4) NOT NULL,
    `DateDebut` datetime(6) NOT NULL,
    `DateFin` datetime(6) NOT NULL,
    `TypeChambreId` char(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
    CONSTRAINT `PK_ReglesTarifaires` PRIMARY KEY (`Id`),
    INDEX `IX_ReglesTarifaires_TypeChambreId` (`TypeChambreId`),
    CONSTRAINT `FK_ReglesTarifaires_TypesChambre_TypeChambreId`
        FOREIGN KEY (`TypeChambreId`) REFERENCES `TypesChambre` (`Id`) ON DELETE CASCADE
) CHARACTER SET=utf8mb4;

CREATE TABLE IF NOT EXISTS `Clients` (
    `Id` char(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
    `Nom` varchar(100) CHARACTER SET utf8mb4 NOT NULL,
    `Prenom` varchar(100) CHARACTER SET utf8mb4 NOT NULL,
    `Telephone` varchar(30) CHARACTER SET utf8mb4 NOT NULL,
    `Pays` varchar(100) CHARACTER SET utf8mb4 NOT NULL,
    `PointsFidelite` int NOT NULL,
    CONSTRAINT `PK_Clients` PRIMARY KEY (`Id`),
    CONSTRAINT `FK_Clients_Utilisateurs_Id`
        FOREIGN KEY (`Id`) REFERENCES `Utilisateurs` (`Id`) ON DELETE CASCADE
) CHARACTER SET=utf8mb4;

CREATE TABLE IF NOT EXISTS `Employes` (
    `Id` char(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
    `Poste` varchar(100) CHARACTER SET utf8mb4 NOT NULL,
    `Role` longtext CHARACTER SET utf8mb4 NOT NULL,
    `DateEmbauche` datetime(6) NOT NULL,
    CONSTRAINT `PK_Employes` PRIMARY KEY (`Id`),
    CONSTRAINT `FK_Employes_Utilisateurs_Id`
        FOREIGN KEY (`Id`) REFERENCES `Utilisateurs` (`Id`) ON DELETE CASCADE
) CHARACTER SET=utf8mb4;

CREATE TABLE IF NOT EXISTS `Reservations` (
    `Id` char(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
    `Reference` varchar(30) CHARACTER SET utf8mb4 NOT NULL,
    `DateArrivee` datetime(6) NOT NULL,
    `DateDepart` datetime(6) NOT NULL,
    `NbPersonnes` int NOT NULL,
    `Statut` longtext CHARACTER SET utf8mb4 NOT NULL,
    `MontantTotal` decimal(18,2) NOT NULL,
    `JetonQr` varchar(500) CHARACTER SET utf8mb4 NOT NULL,
    `ClientId` char(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
    `EmployeId` char(36) CHARACTER SET ascii COLLATE ascii_general_ci NULL,
    CONSTRAINT `PK_Reservations` PRIMARY KEY (`Id`),
    UNIQUE INDEX `IX_Reservations_Reference` (`Reference`),
    INDEX `IX_Reservations_ClientId` (`ClientId`),
    INDEX `IX_Reservations_EmployeId` (`EmployeId`),
    CONSTRAINT `FK_Reservations_Clients_ClientId`
        FOREIGN KEY (`ClientId`) REFERENCES `Clients` (`Id`) ON DELETE RESTRICT,
    CONSTRAINT `FK_Reservations_Employes_EmployeId`
        FOREIGN KEY (`EmployeId`) REFERENCES `Employes` (`Id`) ON DELETE RESTRICT
) CHARACTER SET=utf8mb4;

CREATE TABLE IF NOT EXISTS `Alertes` (
    `Id` char(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
    `Type` longtext CHARACTER SET utf8mb4 NOT NULL,
    `Message` varchar(500) CHARACTER SET utf8mb4 NOT NULL,
    `Severite` longtext CHARACTER SET utf8mb4 NOT NULL,
    `EstLue` tinyint(1) NOT NULL,
    `DateCreation` datetime(6) NOT NULL,
    `ReservationId` char(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
    CONSTRAINT `PK_Alertes` PRIMARY KEY (`Id`),
    INDEX `IX_Alertes_ReservationId` (`ReservationId`),
    CONSTRAINT `FK_Alertes_Reservations_ReservationId`
        FOREIGN KEY (`ReservationId`) REFERENCES `Reservations` (`Id`) ON DELETE CASCADE
) CHARACTER SET=utf8mb4;

CREATE TABLE IF NOT EXISTS `EmailOutbox` (
    `Id` char(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
    `Destinataire` varchar(256) CHARACTER SET utf8mb4 NOT NULL,
    `Sujet` varchar(200) CHARACTER SET utf8mb4 NOT NULL,
    `Corps` longtext CHARACTER SET utf8mb4 NOT NULL,
    `Statut` longtext CHARACTER SET utf8mb4 NOT NULL,
    `Tentatives` int NOT NULL,
    `DateEnvoi` datetime(6) NULL,
    `ReservationId` char(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
    CONSTRAINT `PK_EmailOutbox` PRIMARY KEY (`Id`),
    INDEX `IX_EmailOutbox_ReservationId` (`ReservationId`),
    CONSTRAINT `FK_EmailOutbox_Reservations_ReservationId`
        FOREIGN KEY (`ReservationId`) REFERENCES `Reservations` (`Id`) ON DELETE CASCADE
) CHARACTER SET=utf8mb4;

CREATE TABLE IF NOT EXISTS `NuitsChambre` (
    `Id` char(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
    `Date` datetime(6) NOT NULL,
    `Etat` longtext CHARACTER SET utf8mb4 NOT NULL,
    `PrixApplique` decimal(18,2) NOT NULL,
    `ChambreId` char(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
    `ReservationId` char(36) CHARACTER SET ascii COLLATE ascii_general_ci NULL,
    CONSTRAINT `PK_NuitsChambre` PRIMARY KEY (`Id`),
    UNIQUE INDEX `IX_NuitsChambre_ChambreId_Date` (`ChambreId`, `Date`),
    INDEX `IX_NuitsChambre_ReservationId` (`ReservationId`),
    CONSTRAINT `FK_NuitsChambre_Chambres_ChambreId`
        FOREIGN KEY (`ChambreId`) REFERENCES `Chambres` (`Id`) ON DELETE RESTRICT,
    CONSTRAINT `FK_NuitsChambre_Reservations_ReservationId`
        FOREIGN KEY (`ReservationId`) REFERENCES `Reservations` (`Id`) ON DELETE SET NULL
) CHARACTER SET=utf8mb4;

CREATE TABLE IF NOT EXISTS `Paiements` (
    `Id` char(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
    `Montant` decimal(18,2) NOT NULL,
    `ModePaiement` longtext CHARACTER SET utf8mb4 NOT NULL,
    `Statut` longtext CHARACTER SET utf8mb4 NOT NULL,
    `DatePaiement` datetime(6) NOT NULL,
    `ReservationId` char(36) CHARACTER SET ascii COLLATE ascii_general_ci NOT NULL,
    CONSTRAINT `PK_Paiements` PRIMARY KEY (`Id`),
    INDEX `IX_Paiements_ReservationId` (`ReservationId`),
    CONSTRAINT `FK_Paiements_Reservations_ReservationId`
        FOREIGN KEY (`ReservationId`) REFERENCES `Reservations` (`Id`) ON DELETE CASCADE
) CHARACTER SET=utf8mb4;
