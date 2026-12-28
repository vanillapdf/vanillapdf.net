namespace vanillapdf.net.PdfSyntax
{
    /// <summary>
    /// The access that unlocking an encrypted \ref PdfFile grants
    /// </summary>
    public enum PdfEncryptionAccessType
    {
        /// <summary>
        /// The file is not encrypted, or it is not unlocked yet.
        /// </summary>
        None = 0,

        /// <summary>
        /// The file was unlocked with the user password, the user access permissions apply.
        /// </summary>
        User,

        /// <summary>
        /// The file was unlocked with the owner password, the user access permissions do not apply.
        /// </summary>
        Owner
    };
}
