using System;
using vanillapdf.net.Interop;
using vanillapdf.net.PdfSyntax;
using vanillapdf.net.PdfUtils;
using vanillapdf.net.Utils;

namespace vanillapdf.net.PdfSemantics
{
    /// <summary>
    /// An action to be performed when a link annotation, outline item,
    /// or other trigger is activated.
    /// </summary>
    public class PdfAction : IDisposable
    {
        internal PdfActionSafeHandle ActionHandle { get; }

        internal PdfAction(PdfActionSafeHandle handle)
        {
            ActionHandle = handle;
        }

        /// <summary>
        /// Get the type of this action.
        /// </summary>
        public PdfActionType ActionType
        {
            get
            {
                UInt32 result = NativeMethods.Action_GetActionType(ActionHandle, out PdfActionType data);
                if (result != PdfReturnValues.ERROR_SUCCESS) {
                    throw PdfErrors.GetErrorException(result);
                }

                return EnumUtil<PdfActionType>.CheckedCast(data);
            }
        }

        /// <summary>
        /// Create an action from a dictionary object.
        /// The dictionary must contain a valid action type (S entry).
        /// </summary>
        /// <param name="dictionary">Dictionary object containing action parameters.</param>
        /// <returns>A new action instance.</returns>
        public static PdfAction CreateFromDictionary(PdfDictionaryObject dictionary)
        {
            UInt32 result = NativeMethods.Action_CreateFromDictionary(dictionary.Handle, out var data);
            if (result != PdfReturnValues.ERROR_SUCCESS) {
                throw PdfErrors.GetLastErrorException(result);
            }

            return new PdfAction(data);
        }

        /// <inheritdoc/>
        public virtual void Dispose()
        {
            ActionHandle?.Dispose();
        }
    }
}
