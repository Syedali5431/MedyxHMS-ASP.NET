# Connecting the image archive (PACS)

MedyxHMS does not store medical images. It connects to the PACS the hospital already has, through DICOMweb (DICOM PS3.18).

## Set-up

**Admin > Setup / Settings > Connections > Image archive (PACS)**

| Field | Example |
|---|---|
| DICOMweb address | `https://pacs.example/dicom-web` |
| Viewer address | `https://viewer.example/viewer?StudyInstanceUIDs={StudyUid}` |
| Sign-in | None, user name and password, or access token |

The password is stored encrypted and is sent over https only. It is forgotten when the address changes. **Test the connection** asks the PACS for one study.

## Use

1. The examination is planned and carried out in **Imaging Worklist**. The order number must be the accession number in the PACS.
2. **Link images** finds the study by that number (QIDO-RS). Exactly one study must match, and its patient number must be the one of the order. Otherwise nothing is linked. The same check is made for a study UID typed by hand while the PACS is connected.
3. The page lists the series and shows a small preview of each (WADO-RS rendered). The server fetches the preview after checking the right to the chart; the browser never talks to the PACS. **Previews are for orientation only, not for a diagnosis.**
4. **Open images** opens the hospital's own viewer in a new tab. The viewer has its own sign-in.

## Not implemented, and why

| Item | Reason |
|---|---|
| DICOM modality worklist (C-FIND) | Scanners read their worklist from the PACS or a broker. It needs that system and its set-up at the hospital |
| Storing images from scanners (C-STORE, STOW-RS) | That is the task of the PACS |
| A viewer for diagnosis | It needs a certified product |
