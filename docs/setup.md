# Setting up GitHub and Google Play

Do this once. The commands need Git Bash, the [GitHub CLI](https://cli.github.com/) and `keytool`, which comes with Unity in `Editor/Data/PlaybackEngines/AndroidPlayer/OpenJDK/bin`. Run them in this folder.

## 1. Repository

Allow the workflows to create releases and pull requests:

```sh
gh api --method PUT repos/jLemmings/Tumblepip/actions/permissions/workflow \
  -f default_workflow_permissions=write -F can_approve_pull_request_reviews=true
```

The repository has to be public, or the privacy policy needs another address. For release-please, add the secret `RELEASE_PLEASE_TOKEN` (a fine-grained token with write access to contents, issues and pull requests), or CI won't run on its pull requests. Install the [Renovate app](https://github.com/apps/renovate) for the repository.

## 2. Signing keys

```sh
bash tool/setup_signing.sh
```

Creates the keys in `~/.tumblepip-keys`, or uses the ones already there, and stores them in the repository's secrets. **Back up that folder.**

## 3. Unity account

GitHub signs in to Unity to use your free personal licence. Both commands ask for the value:

```sh
gh secret set UNITY_EMAIL
gh secret set UNITY_PASSWORD
```

If you sign in to Unity with Google or Apple, set a password at [id.unity.com](https://id.unity.com) first. It must not start with `@`: GameCI [can't use such passwords and shows them in the log](https://github.com/game-ci/unity-builder/issues/874).

There is no licence file to upload. Unity no longer creates `.ulf` files for personal licences, and the one on your computer only works there.

## 4. Google Play

Until this is done, the `play` job of a release and the "Store listing" workflow fail with "Publishing to Google Play is not set up yet".

1. In the [Play Console](https://play.google.com/console), choose **Create app**: name `Tumblepip: Dice Puzzle`, English (United States), game, free.
2. Fill in the forms with the answers in [store/README.md](store/README.md).
3. Upload the first `.aab` by hand under **Testing → Internal testing**. Google requires this before it accepts uploads from anywhere else. It has to be signed with the release key from step 2 and have a lower version code than the first automatic release, 0.1.0 (1000). `build/tumblepip-0.0.1.aab` on the computer where the app was made is such a file, with code 1.
4. Open [Cloud Shell](https://shell.cloud.google.com/) with the account that owns Gradoku's project and paste the following. It uses that project and its pool `github`. Only Tumblepip's `master` branch gets access.

   ```sh
   project=gradoku-8c1e5
   number=310777724395
   # The ids of the repository and its owner. Names could be taken over.
   repository_id=1511144794
   owner_id=11320859
   account=tumblepip-publisher@$project.iam.gserviceaccount.com
   gcloud config set project $project
   gcloud iam service-accounts create tumblepip-publisher --display-name="Publishes Tumblepip to Google Play"
   gcloud iam workload-identity-pools providers create-oidc tumblepip --location=global \
     --workload-identity-pool=github \
     --issuer-uri=https://token.actions.githubusercontent.com \
     --attribute-mapping="google.subject=assertion.sub,attribute.repository_id=assertion.repository_id" \
     --attribute-condition="assertion.repository_id == '$repository_id' && assertion.repository_owner_id == '$owner_id' && assertion.ref == 'refs/heads/master'"
   sleep 15
   gcloud iam service-accounts add-iam-policy-binding $account \
     --role=roles/iam.workloadIdentityUser \
     --member="principalSet://iam.googleapis.com/projects/$number/locations/global/workloadIdentityPools/github/attribute.repository_id/$repository_id"
   ```

5. In the Play Console under **Users and permissions**, invite `tumblepip-publisher@gradoku-8c1e5.iam.gserviceaccount.com`. Give it access to Tumblepip only, with the permissions to view app information, to release to testing tracks, to manage the store presence and, until the first release is out, to edit and delete draft apps.
6. Tell GitHub about it:

   ```sh
   gh variable set PLAY_IDENTITY_PROVIDER --body projects/310777724395/locations/global/workloadIdentityPools/github/providers/tumblepip
   gh variable set PLAY_SERVICE_ACCOUNT --body tumblepip-publisher@gradoku-8c1e5.iam.gserviceaccount.com
   ```

7. Publish what failed before. The first command builds and uploads an existing release, the second one updates the store listing:

   ```sh
   gh workflow run release-please.yml -f tag=v0.1.0
   gh workflow run store-listing.yml
   ```

The variable `PLAY_TRACK` chooses where releases go: `alpha` (the closed test, the default), `internal`, `beta` or `production`. Production needs its own permission for the account above. For new personal developer accounts, Google also asks for a closed test before production; the Play Console shows whether that applies.
