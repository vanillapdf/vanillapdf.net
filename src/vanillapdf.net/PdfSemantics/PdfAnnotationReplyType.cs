namespace vanillapdf.net.PdfSemantics
{
    /// <summary>
    /// Relationship of a markup annotation to the annotation it refers to (RT entry),
    /// see <see cref="PdfMarkupAnnotation.InReplyTo"/>.
    /// </summary>
    public enum PdfAnnotationReplyType
    {
        /// <summary>
        /// Undefined uninitialized default value, triggers error when used
        /// </summary>
        Undefined = 0,

        /// <summary>
        /// The annotation is a reply to the annotation it refers to.
        /// </summary>
        Reply,

        /// <summary>
        /// The annotation is grouped with the annotation it refers to.
        /// The group is shown and handled as a single unit.
        /// </summary>
        Group
    };
}
