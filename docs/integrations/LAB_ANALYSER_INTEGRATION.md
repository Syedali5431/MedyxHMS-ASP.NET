# Connecting laboratory analysers

## Formats and connections

| Format | What is read | Connection |
|---|---|---|
| HL7 v2 | Results `ORU^R01` and `OUL^R22`, answered with `ACK` | Network (MLLP), folder, upload |
| ASTM | Records of ASTM E1394, also inside E1381 frames; every checksum is checked | Folder, upload |
| CSV | `sample,code,value,unit,flag` | Folder, upload |

Only published formats are implemented. A manufacturer's own format is added as another `IAnalyserFormat` in `Services/Integration/AnalyserFormats.cs`, written from the manufacturer's documentation.

**Not implemented:** live ASTM over a serial cable or TCP (use the software of the manufacturer that writes files), sending orders to the analyser, and any vendor-specific protocol.

## Set-up

1. **Laboratory Quality > Analysers > Add an analyser** (administrator). For a network analyser enter its IP address and a free port on this server.
2. Open the analyser and link each of its codes to a test (pathologist or administrator). The unit must be the unit of the test.
3. In the analyser, print our accession number as the barcode of the sample. For HL7, choose the field in which the analyser sends it: `SPM-2`, `OBR-2` or `OBR-3`.
4. Send one test sample and compare the result with the print-out of the analyser. Do this for every test before routine use.

Folder connection: files go to `App_Data/analysers/<number>/in` on the server. Set `LabDevices:Folder` in the configuration for another place. Files are moved to `done` and deleted after 30 days.

## What happens to a message

1. It is stored as received. The same message again is counted, not entered twice.
2. Each result is checked. It is entered only if all of these fit: the sample exists in this hospital and has been received, the test, the unit, the patient number (if the analyser sends one), no other value is there, and the last quality control was not rejected.
3. An entered result has the status **In Progress**. A person must check, complete and sign it. Nothing is completed or signed automatically.
4. Something that can solve itself (sample not received yet, control rejected) is tried again after 4, 8, 16, 32 and 64 minutes. Everything else is listed under **Messages that need attention**, and laboratory staff are notified.
5. A person solves the cause and presses **Try again now**, or dismisses the message with a reason.

Values are never converted between units. Corrected results (`OBX-11 = C`) are refused, so that a person decides.

## Answers to a network analyser

| Answer | Meaning |
|---|---|
| `AA` | Stored. Results that did not fit are listed here; the analyser need not repeat them |
| `AE` | The message could not be read |
| `AR` | It could not be stored; send again later |
| none | The message was cut off; the analyser sends it again |

## Security

- MLLP has neither encryption nor a sign-in. A port accepts one IP address only. Put the analysers in a separate laboratory network and open the port in the firewall for that network only.
- Messages contain patient data. They are visible to laboratory staff and administrators of the same hospital.
- Set-up, links, imports and dismissals are in the audit log.
