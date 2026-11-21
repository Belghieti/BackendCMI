using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace CMIBills.MerchantConfiguration.Services.Dtos.TerminalConfigurations
{
    /// <summary>
    /// MULTI-MERCHANT (S5.1 / ADR-009). The payload of
    /// <c>GET /api/merchantconfiguration/terminals/{hostId}/configuration</c>: the one box, and one
    /// entry per merchant standing on it.
    ///
    /// <para>
    /// <b>The hosted entries are <see cref="TpeConfigurationDto"/>, verbatim.</b> That type is the
    /// contract the deployed fleet already parses, and this route reuses it as the array element
    /// rather than inventing a per-merchant shape. Nothing in this file may be pushed down into it:
    /// a field added to <see cref="TpeConfigurationDto"/> for the benefit of hosting would change the
    /// legacy <c>{terminalId}/tpe-configuration</c> payload too, which S5.3 forbids.
    /// </para>
    ///
    /// <para>
    /// <b>Why a device block at all.</b> Everything in a hosted entry describes a merchant. The three
    /// things that describe the <i>hardware</i> — which box this is, its serial, and the single ntfy
    /// topic it subscribes to (ADR-002) — belong to the box and are stated once, not repeated N times
    /// with N-1 copies the device would have to reconcile.
    /// </para>
    /// </summary>
    public class HostConfigurationDto
    {
        /// <summary>The box: hardware identity plus the one topic it listens on.</summary>
        [JsonPropertyName("host")]
        public HostDeviceDto Host { get; set; }

        /// <summary>
        /// One entry per merchant currently on the box. Empty for a box with no merchants yet — an
        /// empty array, never null, so the device can iterate unconditionally.
        ///
        /// <para>
        /// <b>Ordering: by terminal id, and deliberately NOT chronological.</b> The guarantee this
        /// contract makes is that two identical reads produce the same array in the same order, so a
        /// device can diff one response against the last. It is NOT "oldest attachment first" — an
        /// earlier version of this comment said that, and it was never true of the query, which orders
        /// by id because chronology would mean projecting CreationTime out of a read-only view of a
        /// table this service does not own. A device that wants a human ordering should sort on
        /// merchant name itself.
        /// </para>
        /// </summary>
        [JsonPropertyName("hosted")]
        public List<TpeConfigurationDto> Hosted { get; set; } = new List<TpeConfigurationDto>();
    }

    /// <summary>
    /// The device block of <see cref="HostConfigurationDto"/> — what the box is, independent of who
    /// it bills for.
    /// </summary>
    public class HostDeviceDto
    {
        /// <summary>
        /// The host's <c>ExternalTerminalId</c> — the same value <see cref="TpeInfoDto.TerminalId"/>
        /// carries for a merchant entry, so the device reads one identifier format everywhere. For a
        /// Host provisioned by S3.1 this is <c>DEV-{serial}</c>.
        /// </summary>
        [JsonPropertyName("terminal_id")]
        public string TerminalId { get; set; }

        /// <summary>The box's real serial number. A hosted row carries an empty one; the box does not.</summary>
        [JsonPropertyName("serial_number")]
        public string SerialNumber { get; set; }

        /// <summary>The single ntfy subscription for the whole box (ADR-002).</summary>
        [JsonPropertyName("ntfy")]
        public HostNtfyDto Ntfy { get; set; }
    }

    /// <summary>
    /// The box's ntfy subscription: exactly the server and the topic.
    ///
    /// <para>
    /// Deliberately NOT <see cref="NtfyConfigDto"/>. That type also carries <c>access_token</c> and
    /// <c>priority</c>, which no code path has ever populated — reusing it here would put two
    /// permanently-null fields on a brand-new contract and invite a device to start reading them.
    /// </para>
    /// </summary>
    public class HostNtfyDto
    {
        [JsonPropertyName("server_url")]
        public string ServerUrl { get; set; }

        /// <summary>
        /// The topic the box subscribes to — the host's own actor id, registered once by S3.5. A box
        /// whose topic is null was never provisioned and can receive nothing; the service logs that
        /// loudly rather than inventing a topic.
        /// </summary>
        [JsonPropertyName("topic")]
        public string Topic { get; set; }
    }
}
