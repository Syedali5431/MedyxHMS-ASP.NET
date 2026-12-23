# Insurance claims: files and answers

**No insurer is connected directly.** Medyx HMS makes claim files in a layout set up per insurer and reads the insurer's answer files. People send and receive the files in the way agreed with the insurer.

## Steps

1. **Layout** (Administrator, *Insurance Claims > Files for Insurers*): CSV or XML, separator, date format, columns, columns of the answer, and the insurer's words for each status. `Name in the file = our field`, with `*` when the field must not be empty.
2. **Checks before sending:** required fields; amount above zero and not above the bill; the bill belongs to the patient, is not cancelled and is not claimed twice; the policy was valid on the bill date. Claims with a problem cannot be chosen, and the reason is shown. The policy is found by the insurer's name in the patient's insurance record.
3. **File:** Created, Sent (claims become Submitted), Acknowledged (with the insurer's number) or Refused (claims become Rejected). A file can be withdrawn before it is sent.
4. **Answer (CSV):** each line moves one claim through the same steps and amount limits as by hand. Lines that do not fit are listed with the reason and change nothing. The same file is not read twice.
5. **Rejected claims** can go into a new file only with a note of what was corrected.
6. **Money:** a settlement is put on the bill once, on request of a person. *Open questions* lists settlements that are not on a bill, payments below the approved amount, and claims without an answer after 30 days.

Claim history, file steps, downloads, imports and bookings are recorded in the audit log.

## Adding a direct connection

Implement `IClaimFormat` in `Services/Integration/ClaimExchangeService.cs` from the insurer's own description, add it to `Formats`, and add the transport. Do not build one from guesses: the description, test access and an agreement with the insurer are needed first. National formats such as X12 837, FHIR Claim or eClaims are not included.

## Tables

`ClaimProfiles`, `ClaimBatches`, `ClaimBatchLines`, `ClaimResponses`. They are created at start; existing tables are not changed.
