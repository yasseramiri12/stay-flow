# Guide de déploiement en production — StayFlow

Ce document décrit pas à pas le déploiement de **StayFlow** (branche `prod`) sur le VPS Ubuntu sous l'URL publique :

- **StayFlow** : `https://68.221.174.36/stayflow/`
- **Application existante préservée** (**Moroccan News**) : `https://68.221.174.36/`

Architecture cible sur le VPS :

```text
Internet (HTTPS 443)
   │
   ▼
[ Nginx Dockerisé existant ] ──► https://68.221.174.36/           (Moroccan News — inchangé)
   │
   │  réseau Docker : stayflow_proxy (aucun port public ajouté)
   ▼
[ stayflow-app :8080 ]       ──► https://68.221.174.36/stayflow/  (ASP.NET Core 10 + SPA React)
   │
   │  réseau Docker privé : stayflow_internal (internal: true)
   ▼
[ stayflow-mysql :3306 ]     ──► Volume dédié : stayflow_mysql_data (MySQL 8.0, base hotel_reservation)
```

---

## 1. Prérequis du VPS

Sur le serveur Ubuntu :

- **Docker Engine** (`>= 24.x`) et **Docker Compose Plugin** (`docker compose version >= 2.20`)
- **Git** et **OpenSSL** (`sudo apt-get update && sudo apt-get install -y git openssl curl`)
- Au moins **2 Go de RAM** libre (ou 1 Go de RAM + 2 Go de swap pour la compilation multi-stage `.NET 10` + `Vite 8`) et **5 Go d'espace disque** disponible
- Le conteneur **Nginx existant** (qui sert Moroccan News en HTTPS sur 443) actif

Vérification rapide (sans rien modifier) :

```bash
docker --version
docker compose version
docker ps --format "table {{.Names}}\t{{.Image}}\t{{.Ports}}\t{{.Status}}"
df -h
free -m
```

Repérez dans `docker ps` le nom exact du conteneur Nginx existant (noté `<NGINX_CONTAINER>` dans la suite).

---

## 2. Clonage de la branche `prod`

Clonez le dépôt dans un répertoire dédié indépendant de Moroccan News (par exemple `/opt/stayflow`) :

```bash
sudo mkdir -p /opt/stayflow
sudo chown "$USER":"$USER" /opt/stayflow
git clone --branch prod https://github.com/yasseramiri12/stay-flow.git /opt/stayflow
cd /opt/stayflow
git status
```

---

## 3. Variables d'environnement et génération des clés secrètes

Aucun mot de passe ni clé secrète n'est présent dans le code source.

### 3.1 Créer le fichier `.env` protégé

```bash
cd /opt/stayflow
cp .env.example .env
chmod 600 .env
```

### 3.2 Générer des secrets cryptographiques forts

Exécutez les commandes suivantes sur le VPS pour générer chaque secret aléatoire :

```bash
# Mot de passe utilisateur MySQL applicatif (stayflow_app)
openssl rand -base64 32

# Mot de passe root MySQL (administration interne au conteneur uniquement)
openssl rand -base64 32

# Clé de signature JWT (minimum 32 caractères — ici 64 octets encodés en base64)
openssl rand -base64 48

# Clé HMAC-SHA256 des jetons QR (minimum 16 caractères — ici 32 octets en base64)
openssl rand -base64 32

# Mot de passe initial du premier compte Administrateur (minimum 12 caractères)
openssl rand -base64 24
```

### 3.3 Référence complète des variables (`.env`)

| Variable | Obligatoire | Description |
| --- | --- | --- |
| `MYSQL_DATABASE` | Oui | Nom de la base dédiée (`hotel_reservation`) |
| `MYSQL_USER` | Oui | Utilisateur MySQL dédié à StayFlow (`stayflow_app`) |
| `MYSQL_PASSWORD` | Oui | Mot de passe de `stayflow_app` (éviter `;` dans la valeur) |
| `MYSQL_ROOT_PASSWORD` | Oui | Mot de passe root interne du conteneur `stayflow-mysql` |
| `JWT_KEY` | Oui | Clé secrète HMAC-SHA256 des JWT (`>= 32` caractères) |
| `JWT_ISSUER` | Oui | Émetteur JWT (`StayFlow`) |
| `JWT_AUDIENCE` | Oui | Audience JWT (`StayFlow.Api`) |
| `JWT_EXPIRATION_MINUTES` | Non | Durée de validité d'un jeton JWT (`120` par défaut) |
| `QR_SECRET_KEY` | Oui | Clé secrète HMAC-SHA256 des QR codes PDF (`>= 16` caractères, 32+ recommandé) |
| `BOOTSTRAP_ADMIN_EMAIL` | Au 1er lancement | Adresse e-mail du premier compte `Admin` |
| `BOOTSTRAP_ADMIN_PASSWORD` | Au 1er lancement | Mot de passe initial `Admin` (`>= 12` caractères) |
| `BOOTSTRAP_ADMIN_POSTE` | Non | Intitulé du poste (`Directeur` par défaut) |
| `BOOTSTRAP_SEED_CATALOG` | Non | `true` pour créer les types/chambres initiaux si la base est vide |
| `ASPNETCORE_ENVIRONMENT` | Oui | `Production` |
| `REVERSE_PROXY_PATH_BASE` | Oui | `/stayflow` |
| `VITE_BASE_PATH` | Oui | `/stayflow/` |
| `SMTP_HOST`, `SMTP_PORT`, `SMTP_ENABLE_SSL`, `SMTP_USERNAME`, `SMTP_PASSWORD`, `SMTP_FROM_EMAIL`, `SMTP_FROM_NAME` | Non | Paramètres SMTP pour l'envoi asynchrone d'e-mails (`EmailOutboxWorker`) |

> **Important (caractères réservés)** : n'incluez pas le caractère point-virgule `;` ni `$` dans `MYSQL_PASSWORD` afin de préserver la chaîne de connexion ADO.NET et l'interpolation Compose (utilisez par exemple `openssl rand -hex 32` pour des secrets alphanumériques purs).

Exemple de génération directe sans caractère spécial :

```bash
openssl rand -hex 32   # 64 caractères hexadécimaux sûrs
```

---

## 4. Création sécurisée du premier compte Administrateur

Le fichier `DatabaseSeeder` ne contient **aucun compte ni mot de passe codé en dur** :

1. Renseignez `BOOTSTRAP_ADMIN_EMAIL` (ex. `admin@stayflow.ma`) et `BOOTSTRAP_ADMIN_PASSWORD` (mot de passe fort d'au moins **12 caractères**) dans `/opt/stayflow/.env`.
2. Au premier démarrage de `stayflow-app`, `DatabaseSeeder` vérifie s'il existe déjà un employé ayant le rôle `Admin` :
   - **Si aucun `Admin` n'existe** : le compte est créé avec hachage `PBKDF2-HMAC-SHA256` (100 000 itérations + sel aléatoire de 128 bits). Seul l'e-mail est journalisé, jamais le mot de passe.
   - **Si un `Admin` existe déjà** : `DatabaseSeeder` ne fait rien (aucun compte existant n'est jamais écrasé ni réinitialisé).
3. **Bonne pratique post-déploiement** : une fois connecté à `https://68.221.174.36/stayflow/login` avec ce compte administrateur :
   - Videz `BOOTSTRAP_ADMIN_PASSWORD=` dans `/opt/stayflow/.env` afin que le mot de passe initial ne subsiste même plus sur le disque.
   - Créez les comptes réceptionnistes depuis l'interface d'administration (`/stayflow/admin/utilisateurs`).
   - L'inscription publique (`POST /stayflow/api/auth/register`) crée exclusivement des comptes au rôle `Client`.

---

## 5. Création et initialisation de la base MySQL 8.0

La base de données de StayFlow est totalement isolée de Moroccan News :

- Conteneur dédié : `stayflow-mysql` (`mysql:8.0`)
- Volume persistant dédié : `stayflow_mysql_data`
- Réseau privé isolé : `stayflow_internal` (`internal: true`, aucun port `3306` publié sur l'hôte ni sur Internet)
- Script d'initialisation : `Database/Scripts/001_InitialCreate.sql` monté en lecture seule dans `/docker-entrypoint-initdb.d/001_InitialCreate.sql`

Fonctionnement de l'initialisation :

- Lors de la **toute première création** du volume `stayflow_mysql_data`, l'image officielle `mysql:8.0` crée automatiquement la base `hotel_reservation`, l'utilisateur `stayflow_app` et exécute `001_InitialCreate.sql` (`CREATE TABLE IF NOT EXISTS` dans l'ordre des clés étrangères).
- Lors des **redémarrages ou mises à jour ultérieurs**, le volume `stayflow_mysql_data` n'étant pas vide, `/docker-entrypoint-initdb.d/` est ignoré par MySQL : **les données existantes ne sont jamais réinitialisées**.

---

## 6. Construction des images et démarrage de StayFlow

Validez d'abord la configuration Docker Compose :

```bash
cd /opt/stayflow
docker compose -f compose.prod.yaml config > /dev/null && echo "Configuration Compose valide"
```

Construisez l'image multi-stage (`Node 22 + pnpm 12.3.4` → `.NET 10 SDK` → `ASP.NET Core 10 Runtime`) :

```bash
docker compose -f compose.prod.yaml build --pull
```

Démarrez la pile StayFlow en arrière-plan :

```bash
docker compose -f compose.prod.yaml up -d
```

---

## 7. Vérification des conteneurs avant intégration Nginx

Attendez que les deux conteneurs affichent l'état `healthy` :

```bash
docker compose -f compose.prod.yaml ps
docker compose -f compose.prod.yaml logs --tail=80 stayflow-mysql
docker compose -f compose.prod.yaml logs --tail=80 stayflow-app
```

Testez les réponses internes directement depuis `stayflow-app` :

```bash
# 1. Endpoint de santé (vérifie également SELECT 1 sur MySQL)
docker exec stayflow-app curl -fsS http://127.0.0.1:8080/stayflow/api/health && echo

# 2. Endpoint public des types de chambres
docker exec stayflow-app curl -fsS http://127.0.0.1:8080/stayflow/api/types-chambre && echo

# 3. Fallback SPA sur une route interne React Router
docker exec stayflow-app curl -fsSI http://127.0.0.1:8080/stayflow/chambres
```

Vérifiez qu'aucun port hôte n'a été ouvert par StayFlow (`PORTS` ne doit afficher aucune liaison `0.0.0.0:...->...`) :

```bash
docker ps --filter "name=stayflow" --format "table {{.Names}}\t{{.Status}}\t{{.Ports}}"
```

---

## 8. Intégration au Nginx Dockerisé existant (sans interrompre Moroccan News)

> **Règles de sécurité** :
> - Ne modifiez pas le `docker-compose.yml` de Moroccan News.
> - Ne lancez aucun second conteneur Nginx.
> - Sauvegardez systématiquement la configuration Nginx actuelle avant toute édition.
> - Ne rechargez jamais Nginx sans que `nginx -t` ait affiché `syntax is ok` et `test is successful`.

### 8.1 Connecter le conteneur Nginx existant au réseau `stayflow_proxy`

Remplacez `<NGINX_CONTAINER>` par le nom réel du conteneur Nginx existant :

```bash
docker network connect stayflow_proxy <NGINX_CONTAINER>
```

Vérifiez que Nginx résout et joint `stayflow-app:8080` :

```bash
docker exec <NGINX_CONTAINER> getent hosts stayflow-app
```

### 8.2 Sauvegarder la configuration Nginx existante

Identifiez le fichier de configuration HTTPS (port `443`) monté dans `<NGINX_CONTAINER>` :

```bash
docker inspect <NGINX_CONTAINER> --format '{{range .Mounts}}{{.Source}} -> {{.Destination}}{{"\n"}}{{end}}'
```

Créez une copie de sauvegarde horodatée sur l'hôte avant toute modification :

```bash
sudo cp -a /chemin/vers/nginx/conf.d /chemin/vers/nginx/conf.d.bak.$(date +%F_%H%M%S)
```

### 8.3 Inclure le fragment `stayflow.location.conf`

Le fragment prêt à l'emploi se trouve dans `/opt/stayflow/deploy/nginx/stayflow.location.conf`.

Deux méthodes équivalentes :

1. **Par `include` (recommandé)** : copiez `deploy/nginx/stayflow.location.conf` dans un sous-dossier monté dans le conteneur Nginx (ex. `/etc/nginx/snippets/stayflow.location.conf`, pas directement comme `conf.d/*.conf` car il contient des directives `location` devant vivre à l'intérieur du bloc `server { listen 443 ssl ... }`), puis ajoutez dans le bloc `server` HTTPS (`443`) existant :
   ```nginx
   include /etc/nginx/snippets/stayflow.location.conf;
   ```
2. **Par insertion directe** : copiez le contenu de `deploy/nginx/stayflow.location.conf` à l'intérieur du bloc `server { listen 443 ssl ... }` existant, juste avant ou après le `location /` de Moroccan News.

Points techniques garantissant zéro régression sur Moroccan News :
- `location = /stayflow` et `location ^~ /stayflow/` n'interceptent **que** le préfixe `/stayflow`.
- Le modificateur `^~` empêche d'éventuelles règles regex globales de Moroccan News (`location ~* \.(js|css|png)$`) de capturer `/stayflow/assets/*`.
- `resolver 127.0.0.11` + `set $stayflow_upstream http://stayflow-app:8080;` empêche tout blocage de Nginx si `stayflow-app` redémarre.

### 8.4 Tester et recharger Nginx à chaud

```bash
# Validation obligatoire de la syntaxe Nginx
docker exec <NGINX_CONTAINER> nginx -t

# Rechargement à chaud (zéro coupure pour Moroccan News)
docker exec <NGINX_CONTAINER> nginx -s reload
```

---

## 9. Tests HTTPS de validation en production

Depuis votre poste ou le VPS (`-k` uniquement si le certificat IP `68.221.174.36` est auto-signé) :

```bash
# 1. Vérifier que Moroccan News répond toujours normalement à la racine
curl -kI https://68.221.174.36/

# 2. Redirection /stayflow -> /stayflow/
curl -kI https://68.221.174.36/stayflow

# 3. Page d'accueil SPA StayFlow (200 OK, text/html)
curl -kI https://68.221.174.36/stayflow/

# 4. Rechargement direct d'une route interne React Router (200 OK, index.html)
curl -kI https://68.221.174.36/stayflow/chambres
curl -kI https://68.221.174.36/stayflow/login

# 5. Santé API + base MySQL (200 OK, {"status":"Healthy",...})
curl -ksS https://68.221.174.36/stayflow/api/health && echo

# 6. Catalogue public des types de chambres (200 OK, JSON)
curl -ksS https://68.221.174.36/stayflow/api/types-chambre && echo

# 7. Route API inconnue -> 404 application/problem+json (et non HTML)
curl -ki https://68.221.174.36/stayflow/api/route-inexistante
```

Ouvrez ensuite `https://68.221.174.36/stayflow/` dans un navigateur, vérifiez l'absence d'erreur console/réseau (F12), connectez-vous sur `/stayflow/login` avec le compte administrateur initial, puis videz `BOOTSTRAP_ADMIN_PASSWORD=` dans `/opt/stayflow/.env`.

---

## 10. Sauvegardes et restaurations MySQL

### 10.1 Sauvegarde à chaud (`mysqldump` cohérent InnoDB)

```bash
mkdir -p /opt/stayflow/backups
chmod 700 /opt/stayflow/backups

docker exec stayflow-mysql sh -c \
  'exec mysqldump --single-transaction --routines --triggers -u"$MYSQL_USER" -p"$MYSQL_PASSWORD" "$MYSQL_DATABASE"' \
  | gzip > "/opt/stayflow/backups/stayflow_$(date +%F_%H%M%S).sql.gz"
```

### 10.2 Automatisation quotidienne (cron) avec rétention 14 jours

```bash
(crontab -l 2>/dev/null; echo '30 2 * * * docker exec stayflow-mysql sh -c '\''exec mysqldump --single-transaction -u"$MYSQL_USER" -p"$MYSQL_PASSWORD" "$MYSQL_DATABASE"'\'' | gzip > /opt/stayflow/backups/stayflow_$(date +\%F).sql.gz && find /opt/stayflow/backups -name "stayflow_*.sql.gz" -mtime +14 -delete') | crontab -
```

### 10.3 Restauration d'une sauvegarde

```bash
gunzip -c /opt/stayflow/backups/stayflow_YYYY-MM-DD_HHMMSS.sql.gz \
  | docker exec -i stayflow-mysql sh -c 'exec mysql -u"$MYSQL_USER" -p"$MYSQL_PASSWORD" "$MYSQL_DATABASE"'
```

---

## 11. Mises à jour futures

1. **Effectuez une sauvegarde MySQL** (section 10.1).
2. Notez le commit actuellement déployé pour pouvoir revenir en arrière :
   ```bash
   cd /opt/stayflow
   git rev-parse HEAD > /opt/stayflow/.previous_commit
   ```
3. Récupérez la dernière version de la branche `prod` et reconstruisez uniquement l'application :
   ```bash
   cd /opt/stayflow
   git fetch origin
   git checkout prod
   git pull --ff-only origin prod
   docker compose -f compose.prod.yaml build stayflow-app
   docker compose -f compose.prod.yaml up -d --no-deps stayflow-app
   ```
4. Vérifiez l'état et le healthcheck :
   ```bash
   docker compose -f compose.prod.yaml ps
   curl -ksS https://68.221.174.36/stayflow/api/health && echo
   ```

---

## 12. Procédures de retour arrière (Rollback)

### 12.1 Rollback applicatif vers le commit précédent

```bash
cd /opt/stayflow
PREV_COMMIT=$(cat /opt/stayflow/.previous_commit)
git checkout "$PREV_COMMIT"
docker compose -f compose.prod.yaml build stayflow-app
docker compose -f compose.prod.yaml up -d --no-deps stayflow-app
curl -ksS https://68.221.174.36/stayflow/api/health && echo
```

### 12.2 Désactivation immédiate de `/stayflow/` dans Nginx (urgence)

Si vous souhaitez retirer temporairement l'exposition publique de StayFlow sans toucher à Moroccan News :

```bash
# Restaurer la configuration Nginx sauvegardée
sudo cp -a /chemin/vers/nginx/conf.d.bak.<DATE>/* /chemin/vers/nginx/conf.d/
docker exec <NGINX_CONTAINER> nginx -t && docker exec <NGINX_CONTAINER> nginx -s reload

# Arrêter les conteneurs StayFlow (conserve le volume stayflow_mysql_data intact)
cd /opt/stayflow
docker compose -f compose.prod.yaml stop
```
