using System.Linq;
using AutoMapper;
using ITHelpDesk.ServiceDesk.Api.Dtos;
using ITHelpDesk.ServiceDesk.Core.Entities;

namespace ITHelpDesk.ServiceDesk.Api.Mappings;

public class SlaMappingProfile : Profile
{
    public SlaMappingProfile()
    {
        CreateMap<CreateSlaRequest, Sla>();
        CreateMap<UpdateSlaRequest, Sla>();
        CreateMap<CreateCalendarRequest, Calendar>();
        CreateMap<CreateHolidayRequest, Holiday>();

        CreateMap<Sla, SlaDto>()
            .ForMember(dest => dest.Audit, opt => opt.MapFrom(src => src.AuditLog.OrderByDescending(a => a.CreatedUtc)));
        CreateMap<SlaAudit, SlaAuditDto>();
        CreateMap<Calendar, CalendarDto>();
        CreateMap<Holiday, HolidayDto>();
    }
}

