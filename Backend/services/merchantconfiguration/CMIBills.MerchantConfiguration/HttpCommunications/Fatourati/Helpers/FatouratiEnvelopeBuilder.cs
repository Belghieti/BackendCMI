using CMIBills.MerchantConfiguration.Services.Fatourati.Dtos;
using Volo.Abp;
using Volo.Abp.Application.Services;

namespace CMIBills.MerchantConfiguration.HttpCommunications.Fatourati.Helpers
{
    [RemoteService(IsEnabled = false)]
    public class FatouratiEnvelopeBuilder :ApplicationService, IFatouratiEnvelopeBuilder
    {
        public string BuildGetBillers(GetBillersRequest request)
        {
            return $@"<?xml version=""1.0"" encoding=""UTF-8""?>
<soapenv:Envelope xmlns:xsi=""http://www.w3.org/2001/XMLSchema-instance""
                  xmlns:xsd=""http://www.w3.org/2001/XMLSchema""
                  xmlns:soapenv=""http://schemas.xmlsoap.org/soap/envelope/""
                  xmlns:skel=""http://skeleton.services.canalpaiement.unipay.maroctelecommerce.ma""
                  xmlns:soapenc=""http://schemas.xmlsoap.org/soap/encoding/"">
   <soapenv:Header/>
   <soapenv:Body>
      <skel:getListCreanciers soapenv:encodingStyle=""http://schemas.xmlsoap.org/soap/encoding/"">
         <ireq xsi:type=""skel:CreancierRequest"">
            <MAC xsi:type=""xsd:base64Binary"">{request.MAC}</MAC>
            <aquereurID xsi:type=""soapenc:string"">{request.AquereurID}</aquereurID>
            <canalID xsi:type=""soapenc:string"">{request.CanalID}</canalID>
            <dateServeur xsi:type=""soapenc:string"">{request.DateServeur}</dateServeur>
            <modeID xsi:type=""soapenc:string"">{request.ModeID}</modeID>
            <refTxSysPmt xsi:type=""soapenc:string"">{request.RefTxSysPmt}</refTxSysPmt>
            <typeCanal xsi:type=""soapenc:string"">{request.TypeCanal}</typeCanal>
            <categorieCreance xsi:type=""soapenc:string"">{request.CategorieCreance}</categorieCreance>
         </ireq>
      </skel:getListCreanciers>
   </soapenv:Body>
</soapenv:Envelope>";
        }


        public string BuildGetBills(GetBillsRequest request)
        {
            return $@"<?xml version=""1.0"" encoding=""UTF-8""?>
<soapenv:Envelope xmlns:xsi=""http://www.w3.org/2001/XMLSchema-instance""
                  xmlns:xsd=""http://www.w3.org/2001/XMLSchema""
                  xmlns:soapenv=""http://schemas.xmlsoap.org/soap/envelope/""
                  xmlns:skel=""http://skeleton.services.canalpaiement.unipay.maroctelecommerce.ma""
                  xmlns:soapenc=""http://schemas.xmlsoap.org/soap/encoding/"">
   <soapenv:Header/>
   <soapenv:Body>
      <skel:getListCreances soapenv:encodingStyle=""http://schemas.xmlsoap.org/soap/encoding/"">
         <ireq xsi:type=""skel:CreanceRequest"">
            <MAC xsi:type=""xsd:base64Binary"">{request.MAC}</MAC>
            <aquereurID xsi:type=""soapenc:string"">{request.AquereurID}</aquereurID>
            <canalID xsi:type=""soapenc:string"">{request.CanalID}</canalID>
            <dateServeur xsi:type=""soapenc:string"">{request.DateServeur}</dateServeur>
            <modeID xsi:type=""soapenc:string"">{request.ModeID}</modeID>
            <creancierID xsi:type=""soapenc:string"">{request.CreancierID}</creancierID>
            <refTxSysPmt xsi:type=""soapenc:string"">{request.RefTxSysPmt}</refTxSysPmt>
            <typeCanal xsi:type=""soapenc:string"">{request.TypeCanal}</typeCanal>
            <categorieCreance xsi:type=""soapenc:string"">{request.CategorieCreance}</categorieCreance>
         </ireq>
      </skel:getListCreances>
   </soapenv:Body>
</soapenv:Envelope>";
        }

        public string BuildGetForms(GetFormsRequest request)
        {
            return $@"<?xml version=""1.0"" encoding=""UTF-8""?>
<soapenv:Envelope xmlns:xsi=""http://www.w3.org/2001/XMLSchema-instance""
                  xmlns:xsd=""http://www.w3.org/2001/XMLSchema""
                  xmlns:soapenv=""http://schemas.xmlsoap.org/soap/envelope/""
                  xmlns:skel=""http://skeleton.services.canalpaiement.unipay.maroctelecommerce.ma""
                  xmlns:soapenc=""http://schemas.xmlsoap.org/soap/encoding/"">
   <soapenv:Header/>
   <soapenv:Body>
      <skel:getForms soapenv:encodingStyle=""http://schemas.xmlsoap.org/soap/encoding/"">
         <ireq xsi:type=""skel:FormsRequest"">
            <MAC xsi:type=""xsd:base64Binary"">{request.MAC}</MAC>
            <aquereurID xsi:type=""soapenc:string"">{request.AquereurID}</aquereurID>
            <canalID xsi:type=""soapenc:string"">{request.CanalID}</canalID>
            <dateServeur xsi:type=""soapenc:string"">{request.DateServeur}</dateServeur>
            <modeID xsi:type=""soapenc:string"">{request.ModeID}</modeID>
            <creancierID xsi:type=""soapenc:string"">{request.CreancierID}</creancierID>
            <refTxSysPmt xsi:type=""soapenc:string"">{request.RefTxSysPmt}</refTxSysPmt>
            <typeCanal xsi:type=""soapenc:string"">{request.TypeCanal}</typeCanal>
            <creanceID xsi:type=""soapenc:string"">{request.CreanceID}</creanceID>
         </ireq>
      </skel:getForms>
   </soapenv:Body>
</soapenv:Envelope>";
        }
    }
}
