# À faire par toi

Rien ici ne bloque le reste : le jeu avance en attendant.

## Créer le compte développeur Epic (nécessaire pour l'étape 7)

Les libellés du portail peuvent avoir un peu changé.

1. Va sur https://dev.epicgames.com/portal et connecte-toi (ou crée un compte Epic).
2. Accepte les conditions et crée une **organisation** (ton pseudo suffit).
3. Crée un **produit** nommé `Lumera`.
4. Dans les réglages du produit, note : **Product ID**, **Sandbox ID**, **Deployment ID**.
5. Dans les **clients**, crée une politique de type *Peer2Peer*, puis un client qui l'utilise.
   Note **Client ID** et **Client Secret**.
6. Active les services **Connect** (avec *Device ID*), **Lobbies**, **P2P** et **Relay**.
   Tu n'as pas besoin d'activer les comptes Epic pour les joueurs.
7. Copie `config/epic.example.json` en `config/epic.json` et remplis-le.
   `config/epic.json` est ignoré par Git : **ne colle jamais ces valeurs ailleurs**, ni dans une discussion publique.

## À décider quand tu veux
- Ajouter une licence au dépôt (voir `DECISIONS.md`).

## Sauvegarder la clé de signature (important)

Les mises à jour sont signées avec le fichier `~/.lumera/release-key.pem`, qui n'est **que sur ce Mac**.
Copie-le en lieu sûr (clé USB, gestionnaire de mots de passe). Ne l'envoie à personne et ne le mets pas
dans le dépôt. S'il est perdu, il faudra réinstaller le jeu à la main chez tout le monde.
