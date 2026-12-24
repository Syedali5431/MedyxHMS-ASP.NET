# Image archive: verification

24 December 2026. How it works: [DICOM_PACS_INTEGRATION.md](DICOM_PACS_INTEGRATION.md).

**State: tested with a small simulated DICOMweb server. No real archive was available.**

| Test | Result |
|---|---|
| `diagnostics.js` (analysers and image archive) | 22 passed, 0 failed |
| `operations.js` (imaging worklist by hand) | 47 passed, 0 failed |

Covered: finding a study by the order number, refusing images of another patient, series and preview, sign-in for the preview, silent archive, encrypted password, no password over plain http.

## Acceptance of one archive

| No. | Step | Expected | Result |
|---|---|---|---|
| 1 | Enter the address and test the connection | "Connected" | open |
| 2 | Order, plan and carry out an examination; order number is the accession number in the archive | Same number on both sides | open |
| 3 | Link images | Exactly the right study | open |
| 4 | Study with another patient number | Refused | open |
| 5 | One example each of X-ray, CT, MRI, ultrasound | Preview appears, viewer opens the study | open |
| 6 | Large study (over 1,000 images) | Page stays usable | open |
| 7 | Switch the archive off | Clear message; the rest works | open |
| 8 | Password wrong or expired | Clear message, nothing shown | open |
| 9 | Radiologist reads ten studies through the link | Always the right patient | open |
| 10 | Radiologist signs | | open |

The preview is for finding the study, not for a diagnosis. Worklists for scanners and storing images are tasks of the archive.
