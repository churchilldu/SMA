// PDFium is not thread-safe: every test class that calls it joins this collection, so they run one after another.
namespace SuperMemoAssistant.Tests.Pdfium;

using Xunit;

[CollectionDefinition("PDFium")]
public sealed class PdfiumCollection;
