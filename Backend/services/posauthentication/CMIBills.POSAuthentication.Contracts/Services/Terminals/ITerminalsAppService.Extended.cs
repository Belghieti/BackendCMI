using CMIBills.POSAuthentication.Services.Dtos.Terminals;
using Volo.Abp.Application.Dtos;

namespace CMIBills.POSAuthentication.Terminals
{
    public partial interface ITerminalsAppService
    {
        //Write your custom code here...

        /// <summary>
        /// Verify a terminal by code against PDV, update imprint/public key,
        /// and return the updated terminal.
        /// </summary>
        Task<TerminalDto> VerifyTerminalAsync(TerminalVerificationRequestDto input);

        // Terminal CRUD with Actor
        Task<TerminalDto> CreateWithActorAsync(CreateTerminalWithActorDto input);
        Task<TerminalDto> UpdateWithActorAsync(Guid terminalId, UpdateTerminalWithActorDto input);

        /// <summary>
        /// Authenticated provisioning of a SoftPOS device code (ANDROID_ID) as the terminal SerialNumber.
        /// </summary>
        Task<TerminalDto> SetSoftPosDeviceCodeAsync(Guid terminalId, SetSoftPosDeviceCodeDto input);

        Task DeleteWithActorAsync(Guid terminalId, bool deleteActor = true);
        Task<TerminalWithActorDto> GetTerminalWithActorAsync(Guid terminalId);

        // Get list of terminals with actors, paginated
        Task<PagedResultDto<TerminalWithActorDto>> GetTerminalsWithActorsAsync(GetTerminalsWithActorsInput input);

        // ==================================================== MULTI-MERCHANT hosted terminals (S3.6)
        //
        // Exposed over HTTP by TerminalHostingController at the routes the architecture names
        // (GET / POST / DELETE  api/posauthentication/terminals/{hostId}/hosted[/{hostedId}]), NOT by
        // ABP's conventional routing - the implementations carry [RemoteService(false)] so there is
        // exactly one way in, and the back-office permission check is the controller's HTTP filter.

        /// <summary>The merchants currently hosted on <paramref name="hostId"/>, oldest first.</summary>
        Task<ListResultDto<TerminalDto>> GetHostedTerminalsAsync(Guid hostId);

        /// <summary>
        /// Attaches an existing terminal to a host: it becomes one of the merchants that box bills for.
        /// Idempotent when it is already attached to that same host. The host's hardware identity and
        /// its single ntfy topic are untouched - attaching a merchant never re-provisions the box.
        ///
        /// <para>
        /// The ATTACHED row, on the other hand, is normalised to the same hosted shape a create would
        /// have given it: it gives up its serial, its imprint, any SoftPOS marking, its terminal type
        /// (which becomes the host's) and its own ntfy topic. A merchant on someone else's hardware
        /// owns none of those. Refused with <c>POSAuth:Terminal:HostedTopicRemovalFailed</c> if the
        /// topic cannot be given up, since a box carries exactly one.
        /// </para>
        /// </summary>
        Task<TerminalDto> AttachHostedTerminalAsync(Guid hostId, Guid hostedId);

        /// <summary>
        /// The exact inverse of <see cref="AttachHostedTerminalAsync"/>: unlinks the merchant from the
        /// box, deleting nothing. Use <see cref="DeleteWithActorAsync"/> to remove the merchant for
        /// good.
        /// </summary>
        Task<TerminalDto> DetachHostedTerminalAsync(Guid hostId, Guid hostedId);

        // ================================================================ D1 - authenticated re-key
        //
        // Exposed over HTTP by TerminalPublicKeyController at
        // POST api/posauthentication/terminals/{terminalId}/public-key, NOT by ABP's conventional
        // routing: the implementation carries [RemoteService(false)] so the permission check and the
        // actor-scope gate on the controller are the only way in.

        /// <summary>
        /// Replaces a terminal's public key. The counterpart of enrolment's bind-on-first-use rule
        /// (D1): <c>verify-reference</c> is anonymous and therefore may only ever BIND a key, so
        /// changing one - replaced hardware, a re-imaged device, a rotation - has to be an
        /// authenticated, permission-gated, actor-scoped action instead.
        ///
        /// <para>
        /// Idempotent: re-sending the key already on file writes nothing. Refused with
        /// <c>POSAuth:Terminal:HostedTerminalHasNoKeyPair</c> on a hosted row, which holds no key pair
        /// of its own.
        /// </para>
        /// </summary>
        Task<TerminalDto> RekeyTerminalAsync(Guid terminalId, RekeyTerminalDto input);

        /// <summary>
        /// Unbinds the terminal public key, after confirming the caller echoed the key currently on
        /// file, so a replaced device can enrol the key it generated itself.
        /// </summary>
        Task<TerminalDto> ResetPublicKeyAsync(Guid terminalId, ResetTerminalPublicKeyDto input);
    }
}