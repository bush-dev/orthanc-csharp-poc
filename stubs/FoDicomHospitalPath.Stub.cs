// OPTIONAL STUB — not compiled into the PoC project.
// Documents the hospital / INFINITT native DICOM path without claiming an implementation.
//
// Compiled fo-dicom demo in this repo (synthetic file only):
//   src/OrthancCsharpPoc/Dicom/FoDicomLocalDemo.cs
//   CLI: --write-sample-dicom <path.dcm>
//
// A typical hospital stack pairs Orthanc (research REST / store) with INFINITT and fo-dicom
// for modality worklist / C-STORE / C-FIND on the clinical side.
//
// Hypothetical sketch only (NOT implemented here):
//
//   // using FellowOakDicom;
//   // using FellowOakDicom.Network;
//   //
//   // var client = DicomClientFactory.Create("pacs.hospital.local", 11112, false, "RESEARCH_SCU", "INFINITT_SCP");
//   // await client.AddRequestAsync(new DicomCFindRequest(DicomQueryRetrieveLevel.Study));
//   // await client.SendAsync();
//
// This repository focuses on Orthanc REST via HttpClient. Do not mix PHI into this research PoC.

namespace OrthancCsharpPoc.Stubs;

/// <summary>Marker type documenting the fo-dicom hospital path (not used at runtime).</summary>
public static class FoDicomHospitalPathStub
{
    public const string Note =
        "Hospital/native DICOM (INFINITT) would use fo-dicom networking; this PoC only demos local synthetic DICOM via FoDicomLocalDemo + Orthanc HttpClient.";
}
