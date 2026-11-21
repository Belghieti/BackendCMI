// This file is part of TerminalsClientProxy, you can customize it here
// ReSharper disable once CheckNamespace
using Microsoft.AspNetCore.Mvc;
using Volo.Abp;

namespace CMIBills.POSAuthentication.Terminals;

public partial class TerminalsClientProxy
{
    [NonAction]
    [ApiExplorerSettings(IgnoreApi = true)]
    [RemoteService(IsEnabled = false)]
    public virtual System.Threading.Tasks.Task<TerminalDto> VerifyTerminalAsync(TerminalVerificationRequestDto input)
    {
        throw new System.NotSupportedException("VerifyTerminalAsync is not exposed by the remote service.");
    }
}
