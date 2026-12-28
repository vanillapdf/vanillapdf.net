namespace vanillapdf.net.PdfSemantics
{
    /// <summary>
    /// The changes a certification signature permits (the P entry of the DocMDP transform parameters)
    /// </summary>
    public enum PdfCertificationLevelType
    {
        /// <summary>
        /// Undefined uninitialized default value, triggers error when used
        /// </summary>
        Undefined = 0,

        /// <summary>
        /// No changes to the document are permitted.
        /// </summary>
        NoChanges,

        /// <summary>
        /// Filling in forms, instantiating page templates and signing are permitted.
        /// </summary>
        FormFillingAndSigning,

        /// <summary>
        /// In addition to <see cref="FormFillingAndSigning"/>, creating, deleting and modifying annotations is permitted.
        /// </summary>
        FormFillingSigningAndAnnotations
    };
}
