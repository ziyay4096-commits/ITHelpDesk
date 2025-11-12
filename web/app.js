const serviceDeskBaseUrl = 'http://localhost:5001';
const telemetryBaseUrl = 'http://localhost:5000';
const DASHBOARD_REFRESH_INTERVAL_MS = 60_000;

const jsonPretty = (payload) => {
    if (!payload) return '';
    try {
        return JSON.stringify(payload, null, 2);
    } catch (err) {
        return String(payload);
    }
};

const handleError = async (response) => {
    const text = await response.text();
    let detail = text;
    try {
        detail = JSON.stringify(JSON.parse(text), null, 2);
    } catch (_) {
        // text parse error yoksa ham string kalsın
    }
    throw new Error(`${response.status} ${response.statusText}\n${detail}`);
};

const postJson = async (url, data) => {
    const response = await fetch(url, {
        method: 'POST',
        headers: {
            'Content-Type': 'application/json'
        },
        body: JSON.stringify(data)
    });

    if (!response.ok) {
        await handleError(response);
    }
    return response.json();
};

const getJson = async (url) => {
    const response = await fetch(url, {
        headers: {
            'Accept': 'application/json'
        }
    });
    if (!response.ok) {
        await handleError(response);
    }
    return response.json();
};

const formatDateTime = (value) => {
    if (!value) return '-';
    return new Intl.DateTimeFormat('tr-TR', {
        dateStyle: 'short',
        timeStyle: 'medium'
    }).format(value);
};

const renderDashboard = () => {
    if (!window.React || !window.ReactDOM) {
        console.warn('React kütüphaneleri yüklenemedi; dashboard render edilmedi.');
        return;
    }

    const { createElement: h, useState, useEffect, useCallback, useMemo } = React;

    const StatCard = ({ title, value, caption, tone }) => {
        const classes = ['stat-card'];
        if (tone) {
            classes.push(`stat-${tone}`);
        }

        return h(
            'div',
            { className: classes.join(' ') },
            h('div', { className: 'stat-title' }, title),
            h('div', { className: 'stat-value' }, value ?? '—'),
            caption ? h('div', { className: 'stat-caption' }, caption) : null
        );
    };

    const TicketStatusPills = ({ statuses }) => {
        if (!statuses.length) {
            return h('p', { className: 'muted-text' }, 'Durum dağılımı bulunamadı.');
        }

        return h(
            'div',
            { className: 'status-pill-row' },
            statuses.map(([status, count]) =>
                h(
                    'span',
                    { key: status, className: 'status-pill' },
                    `${status}: ${count}`
                )
            )
        );
    };

    const AgentHighlightList = ({ agent }) => {
        const items = [
            ['Komut Kuyruğu (Bekleyen)', agent.PendingCommands],
            ['Komut Kuyruğu (Devam)', agent.InProgressCommands],
            ['Komut Kuyruğu (Başarısız)', agent.FailedCommands],
            ['24s Log Kaydı', agent.LogsLast24h],
            ['Aktif Alert', agent.ActiveAlerts],
            ['Policy Atanmış Ajan', agent.AgentsWithPolicy]
        ];

        return h(
            'ul',
            { className: 'agent-highlight-list' },
            items.map(([label, value]) =>
                h(
                    'li',
                    { key: label },
                    h('span', { className: 'label' }, label),
                    h(
                        'span',
                        {
                            className: [
                                'value',
                                label.includes('Alert') && value > 0 ? 'value-warning' : ''
                            ].join(' ')
                        },
                        value ?? '0'
                    )
                )
            )
        );
    };

    const DashboardApp = () => {
        const [state, setState] = useState({
            loading: true,
            error: null,
            data: null,
            updatedAt: null
        });

        const fetchSummary = useCallback(async () => {
            setState((prev) => ({
                ...prev,
                loading: true,
                error: null
            }));

            try {
                const result = await getJson(`${serviceDeskBaseUrl}/api/dashboard`);
                setState({
                    loading: false,
                    error: null,
                    data: result,
                    updatedAt: new Date()
                });
            } catch (err) {
                setState((prev) => ({
                    ...prev,
                    loading: false,
                    error: err.message,
                    updatedAt: new Date()
                }));
            }
        }, []);

        useEffect(() => {
            fetchSummary();
            const timer = window.setInterval(fetchSummary, DASHBOARD_REFRESH_INTERVAL_MS);
            return () => window.clearInterval(timer);
        }, [fetchSummary]);

        const overview = state.data?.TicketOverview ?? {};
        const agent = state.data?.AgentHealth ?? {};

        const statusEntries = useMemo(() => {
            if (!overview.TicketsByStatus) return [];
            return Object.entries(overview.TicketsByStatus);
        }, [overview.TicketsByStatus]);

        const totalTickets = overview.TotalTickets ?? '0';
        const openTickets = overview.OpenTickets ?? '0';
        const createdLastDay = overview.TicketsCreatedLast24h ?? '0';
        const resolvedLastDay = overview.TicketsResolvedLast24h ?? '0';
        const avgResolutionHours = overview.AverageResolutionHours;

        return h(
            'div',
            { className: 'dashboard-container' },
            h(
                'div',
                { className: 'dashboard-toolbar' },
                h(
                    'div',
                    { className: 'dashboard-meta' },
                    h('span', { className: 'meta-pill' }, `Servis: ${serviceDeskBaseUrl}`),
                    h(
                        'span',
                        { className: 'meta-pill' },
                        `Son Güncelleme: ${formatDateTime(state.updatedAt)}`
                    )
                ),
                h(
                    'div',
                    { className: 'dashboard-actions' },
                    h(
                        'button',
                        {
                            type: 'button',
                            className: 'refresh-button',
                            onClick: fetchSummary,
                            disabled: state.loading
                        },
                        state.loading ? 'Yenileniyor...' : 'Şimdi Yenile'
                    )
                )
            ),
            state.error
                ? h(
                      'div',
                      { className: 'dashboard-error' },
                      `Veri alınırken hata oluştu: ${state.error}`
                  )
                : null,
            state.data
                ? h(
                      'div',
                      { className: 'dashboard-content' },
                      h(
                          'div',
                          { className: 'dashboard-grid' },
                          h(StatCard, {
                              title: 'Toplam Ticket',
                              value: totalTickets
                          }),
                          h(StatCard, {
                              title: 'Açık Ticket',
                              value: openTickets,
                              tone: openTickets > 0 ? 'warning' : ''
                          }),
                          h(StatCard, {
                              title: 'Son 24 Saatte Açılan',
                              value: createdLastDay
                          }),
                          h(StatCard, {
                              title: 'Son 24 Saatte Çözülen',
                              value: resolvedLastDay
                          }),
                          h(StatCard, {
                              title: 'Ortalama Çözüm Süresi',
                              value:
                                  typeof avgResolutionHours === 'number'
                                      ? avgResolutionHours.toFixed(1)
                                      : '—',
                              caption:
                                  typeof avgResolutionHours === 'number'
                                      ? 'Saat'
                                      : undefined
                          })
                      ),
                      h(
                          'div',
                          { className: 'dashboard-grid wide' },
                          h(
                              'div',
                              { className: 'dashboard-panel' },
                              h('h3', null, 'Ticket Durum Dağılımı'),
                              h(TicketStatusPills, { statuses: statusEntries })
                          ),
                          h(
                              'div',
                              { className: 'dashboard-panel' },
                              h('h3', null, 'Ajan Sağlık Özeti'),
                              h(
                                  'div',
                                  { className: 'agent-top-stats' },
                                  h(StatCard, {
                                      title: 'Kayıtlı Ajan',
                                      value: agent.KnownAgents ?? '0'
                                  }),
                                  h(StatCard, {
                                      title: 'Online',
                                      value: agent.OnlineAgents ?? '0',
                                      tone: 'success'
                                  }),
                                  h(StatCard, {
                                      title: 'Offline',
                                      value: agent.OfflineAgents ?? '0',
                                      tone: agent.OfflineAgents > 0 ? 'warning' : ''
                                  })
                              ),
                              h(AgentHighlightList, { agent })
                          )
                      )
                  )
                : h(
                      'div',
                      { className: 'dashboard-state' },
                      state.loading ? 'Veri yükleniyor...' : 'Henüz veri bulunamadı.'
                  )
        );
    };

    const mountNode = document.getElementById('dashboard-root');
    if (!mountNode) {
        return;
    }

    const root = ReactDOM.createRoot(mountNode);
    root.render(h(DashboardApp));
};

const attachTicketForm = () => {
    const form = document.getElementById('ticketForm');
    const output = document.getElementById('ticketResponse');

    form.addEventListener('submit', async (evt) => {
        evt.preventDefault();
        output.textContent = 'Gönderiliyor...';
        const formData = new FormData(form);
        const payload = Object.fromEntries(formData.entries());
        payload.requesterId = Number(payload.requesterId);
        payload.ownerTeamId = payload.ownerTeamId ? Number(payload.ownerTeamId) : null;
        try {
            const result = await postJson(`${serviceDeskBaseUrl}/api/tickets`, payload);
            output.textContent = jsonPretty(result);
        } catch (err) {
            output.textContent = err.message;
        }
    });
};

const attachListForm = () => {
    const form = document.getElementById('listForm');
    const output = document.getElementById('listResponse');

    form.addEventListener('submit', async (evt) => {
        evt.preventDefault();
        output.textContent = 'Yükleniyor...';
        const formData = new FormData(form);
        const params = new URLSearchParams();
        formData.forEach((value, key) => {
            if (value) params.append(key, value);
        });
        const query = params.toString();
        try {
            const result = await getJson(`${serviceDeskBaseUrl}/api/tickets?${query}`);
            output.textContent = jsonPretty(result);
        } catch (err) {
            output.textContent = err.message;
        }
    });
};

const attachCommandForm = () => {
    const form = document.getElementById('commandForm');
    const output = document.getElementById('commandResponse');

    form.addEventListener('submit', async (evt) => {
        evt.preventDefault();
        output.textContent = 'Gönderiliyor...';
        const formData = new FormData(form);
        const payload = Object.fromEntries(formData.entries());
        payload.kartId = Number(payload.kartId);
        payload.maxRetryCount = payload.maxRetryCount ? Number(payload.maxRetryCount) : 0;
        try {
            const result = await postJson(`${serviceDeskBaseUrl}/api/agent-commands`, payload);
            output.textContent = jsonPretty(result);
        } catch (err) {
            output.textContent = err.message;
        }
    });
};

const checkCorsWarning = () => {
    if (window.location.protocol === 'file:' || window.location.hostname !== 'localhost') {
        const warning = document.createElement('p');
        warning.className = 'warning';
        warning.textContent = 'Not: Bu sayfayı dosya sistemi üzerinden açıyorsanız, tarayıcı CORS kısıtlamaları API çağrılarını engelleyebilir.';
        document.querySelector('#playground').prepend(warning);
    }
};

window.addEventListener('DOMContentLoaded', () => {
    attachTicketForm();
    attachListForm();
    attachCommandForm();
    checkCorsWarning();
    renderDashboard();
});
