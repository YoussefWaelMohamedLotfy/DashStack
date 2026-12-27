import { useState } from "react";
import { Button, Callout, Card, Tab, Tabs, Tag } from "@blueprintjs/core";
import { Chart, Icon, StatTile, html, useAlta, useRpc, useStream, useVisible } from "codealta";

const COLUMNS = [
    { key: "In Progress", intent: "primary", icon: "play" },
    { key: "Under Review", intent: "warning", icon: "eye" },
    { key: "Completed", intent: "success", icon: "check-circle" },
];

export default function FactoryTracker() {
    const alta = useAlta();
    const visible = useVisible();
    const first = useRpc("tracker.get");
    const live = useStream("tracker.watch");
    const view = live.latest ?? first.data;
    const [tab, setTab] = useState("board");
    const [problem, setProblem] = useState(null);

    async function invoke(name, input = {}) {
        setProblem(null);
        try {
            await alta.rpc.invoke(name, input, { signal: alta.closed });
        } catch (error) {
            if (!alta.closed.aborted) setProblem(`${error.code}: ${error.message}`);
        }
    }

    if (!view) {
        return html`<div style=${{ padding: 16 }}>
            ${first.error || live.error
                ? html`<${Callout} intent="danger" title="Factory Tracker failed to load">${(first.error ?? live.error).message}<//>`
                : html`<span className="alta-muted">Loading Factory runs…</span>`}
        </div>`;
    }

    const chartOption = {
        xAxis: { type: "category", data: COLUMNS.map(c => c.key) },
        yAxis: { type: "value", minInterval: 1 },
        series: [{
            name: "Runs",
            type: "bar",
            data: [view.inProgressCount, view.underReviewCount, view.completedCount],
        }],
    };

    const statusIntent = raw => {
        if (raw === "succeeded" || raw === "completed" || raw === "done") return "success";
        if (raw === "failed" || raw === "cancelled") return "danger";
        if (raw === "waiting" || raw === "paused") return "warning";
        return "primary";
    };

    const renderCard = run => html`
        <${Card} key=${run.id} compact style=${{ display: "flex", flexDirection: "column", gap: 6 }}>
            <div style=${{ display: "flex", justifyContent: "space-between", alignItems: "center", gap: 8 }}>
                <span className="alta-muted" style=${{ fontSize: 11, fontWeight: 700, fontFamily: "monospace" }}>${run.id}</span>
                <${Tag} minimal intent=${statusIntent(run.rawStatus)}>${run.rawStatus}<//>
            </div>
            <div style=${{ fontWeight: 600, fontSize: 13, wordBreak: "break-word" }}>${run.workflow}</div>
            <div className="alta-muted" style=${{ fontSize: 11, display: "flex", gap: 8, flexWrap: "wrap" }}>
                <span>${run.activeBlock}</span>
                <span>·</span>
                <span>${run.createdAt}</span>
            </div>
            <div className="alta-muted" style=${{ fontSize: 11 }}>${run.detail}</div>
        <//>`;

    return html`
        <div style=${{ padding: 16, display: "flex", flexDirection: "column", gap: 14 }}>
            <div style=${{ display: "flex", alignItems: "center", justifyContent: "space-between", gap: 12, flexWrap: "wrap" }}>
                <div style=${{ display: "flex", alignItems: "center", gap: 8 }}>
                    <h3 style=${{ margin: 0 }}>Factory Tracker</h3>
                    <${Tag} intent=${view.isLive ? "success" : "warning"} round>${view.isLive ? "Live" : "Paused"}<//>
                    <span className="alta-muted" style=${{ fontSize: 12 }}>Updated ${view.updatedAt}</span>
                </div>
                <div style=${{ display: "flex", gap: 8 }}>
                    <${Button} small icon="refresh" onClick=${() => invoke("tracker.refresh")}>Refresh<//>
                    <${Button} small icon=${view.isLive ? "pause" : "play"} onClick=${() => invoke("tracker.toggle_live")}>
                        ${view.isLive ? "Pause" : "Resume"}
                    <//>
                </div>
            </div>

            <div style=${{ display: "grid", gridTemplateColumns: "repeat(auto-fit, minmax(140px, 1fr))", gap: 10 }}>
                <${StatTile} label="Total Runs" value=${String(view.total)} />
                <${StatTile} label="In Progress" value=${String(view.inProgressCount)} />
                <${StatTile} label="Under Review" value=${String(view.underReviewCount)} />
                <${StatTile} label="Completed" value=${String(view.completedCount)} />
            </div>

            ${(problem || view.fetchError) && html`<${Callout} intent="warning" icon="warning-sign">${problem ?? view.fetchError}<//>`}

            <${Tabs} id="factory-tracker-tabs" selectedTabId=${tab} onChange=${id => setTab(String(id))}>
                <${Tab} id="board" title="Board" panel=${html`
                    <div style=${{ display: "grid", gridTemplateColumns: "repeat(auto-fit, minmax(240px, 1fr))", gap: 12, alignItems: "start" }}>
                        ${COLUMNS.map(col => {
                            const items = view.runs.filter(r => r.column === col.key);
                            return html`
                                <div key=${col.key} style=${{ display: "flex", flexDirection: "column", gap: 8 }}>
                                    <div style=${{ display: "flex", alignItems: "center", gap: 6, fontWeight: 700, fontSize: 13 }}>
                                        <${Icon} name=${col.icon} />
                                        <span>${col.key}</span>
                                        <${Tag} round minimal intent=${col.intent}>${items.length}<//>
                                    </div>
                                    ${items.length === 0
                                        ? html`<div className="alta-muted" style=${{ fontSize: 12, padding: "8px 0" }}>No runs</div>`
                                        : items.map(renderCard)}
                                </div>`;
                        })}
                    </div>`} />
                <${Tab} id="chart" title="Status Chart" panel=${html`
                    <${Chart} option=${chartOption} ariaLabel="Runs by status" height=${260} visible=${visible} />`} />
            <//>
        </div>`;
}
