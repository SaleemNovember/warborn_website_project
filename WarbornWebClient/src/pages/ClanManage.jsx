import { useRef, useState } from "react"
import { Link, useNavigate } from "react-router-dom"
import { clansApi } from "../api/clans"
import { ErrorMessage } from "../components/ErrorMessage"
import { useAuth } from "../context/AuthContext"
import { useApiQuery } from "../hooks/useApiQuery"
import { useAsyncAction } from "../hooks/useAsyncAction"
import { usePageTitle } from "../hooks/usePageTitle"
import { formatDate } from "../utils/formatDate"
import "../global.css"

const ClanManage = () => {
    const { token, user, updateUser, refreshUser } = useAuth()
    const navigate = useNavigate()
    const clanId = user?.clanId ?? null
    const isLeader = user?.clanRole === "Leader"
    const [notice, setNotice] = useState("")
    const [activeAction, setActiveAction] = useState(null)
    const lastActionRef = useRef(null)

    usePageTitle("Manage clan")

    const clanQuery = useApiQuery(
        ({ signal }) => clansApi.getById(clanId, { signal }),
        { deps: [clanId], enabled: Boolean(clanId) }
    )

    const rosterQuery = useApiQuery(
        ({ signal }) => clansApi.getMembers(clanId, { signal }),
        { deps: [clanId], enabled: Boolean(clanId) }
    )

    const pendingQuery = useApiQuery(
        ({ signal }) => clansApi.getJoinRequests(clanId, token, { signal }),
        { deps: [clanId, token, isLeader], enabled: Boolean(clanId && token && isLeader) }
    )

    const { error: actionError, pending: actionPending, run } = useAsyncAction(
        (action) => {
            switch (action.type) {
                case "accept":
                    return clansApi.acceptMember(token, clanId, action.memberId)
                case "reject":
                    return clansApi.rejectMember(token, clanId, action.memberId)
                case "kick":
                    return clansApi.kickMember(token, clanId, action.memberId)
                case "transfer":
                    return clansApi.transferLeadership(token, clanId, action.memberId)
                case "leave":
                    return clansApi.leave(token, clanId)
                case "disband":
                    return clansApi.disband(token, clanId)
                default:
                    return Promise.reject(new Error("Unknown clan action."))
            }
        },
        {
            onSuccess: () => {
                const action = lastActionRef.current
                setActiveAction(null)

                if (!action) return

                if (action.type === "disband" || action.type === "leave") {
                    updateUser({ clanId: null, clanName: null, clanRole: "" })
                    navigate("/clan")
                    return
                }

                if (action.type === "transfer") {
                    updateUser({ clanRole: "Militia" })
                }

                rosterQuery.refetch()
                pendingQuery.refetch()
                refreshUser().catch(() => {})
                setNotice(action.successMessage)
            },
            onError: () => {
                setActiveAction(null)
            },
        }
    )

    const clan = clanQuery.data
    const roster = rosterQuery.data ?? []
    const pendingRequests = pendingQuery.data ?? []

    const handleAction = (action) => {
        lastActionRef.current = action
        setActiveAction(action)
        setNotice("")
        run(action)
    }

    const handleAccept = (request) => {
        handleAction({
            type: "accept",
            memberId: request.memberId,
            successMessage: `Accepted ${request.memberName}'s join request.`,
        })
    }

    const handleReject = (request) => {
        if (window.confirm(`Reject ${request.memberName}'s join request?`)) {
            handleAction({
                type: "reject",
                memberId: request.memberId,
                successMessage: `Rejected ${request.memberName}'s join request.`,
            })
        }
    }

    const handleKick = (member) => {
        if (window.confirm(`Remove ${member.name} from the clan?`)) {
            handleAction({
                type: "kick",
                memberId: member.id,
                successMessage: `Removed ${member.name} from the clan.`,
            })
        }
    }

    const handleTransfer = (member) => {
        if (window.confirm(`Make ${member.name} the clan leader? You will become a militia member.`)) {
            handleAction({
                type: "transfer",
                memberId: member.id,
                successMessage: `Transferred leadership to ${member.name}.`,
            })
        }
    }

    const handleLeave = () => {
        if (window.confirm("Leave this clan?")) {
            handleAction({
                type: "leave",
                successMessage: "You left the clan.",
            })
        }
    }

    const handleDisband = () => {
        if (window.confirm("Disband this clan? All remaining members will be removed.")) {
            handleAction({
                type: "disband",
                successMessage: "Clan disbanded.",
            })
        }
    }

    const isActionActive = (type, memberId) => {
        return actionPending
            && activeAction?.type === type
            && (memberId === undefined || activeAction?.memberId === memberId)
    }

    if (!clanId) {
        return (
            <div>
                <header className="welcome-text">
                    <h1>Clan Management</h1>
                </header>

                <section className="panel" aria-labelledby="no-clan-heading">
                    <h2 id="no-clan-heading">You are not in a clan</h2>
                    <p>Join an existing clan or create your own to manage it here.</p>
                    <div className="button-row">
                        <Link className="button-link" to="/clan">Browse clans</Link>
                        <Link className="button-link" to="/clan/create">Create a clan</Link>
                    </div>
                </section>
            </div>
        )
    }

    const establishDate = formatDate(clan?.createAt)

    return (
        <div>
            <header className="welcome-text">
                <h1>Manage Clan</h1>
                <h2>{clan?.name ?? "Your clan"}</h2>
            </header>

            {notice && <p className="form-success" role="status">{notice}</p>}
            {actionError && <ErrorMessage error={actionError.message} />}

            {clanQuery.loading && (
                <p className="status-message" role="status">Loading clan...</p>
            )}
            {clanQuery.error && <ErrorMessage error={clanQuery.error.message} />}

            {!clanQuery.loading && !clanQuery.error && (
                <section className="panel" aria-labelledby="clan-overview-heading">
                    <h2 id="clan-overview-heading">Clan Detail</h2>
                    <dl className="detail-list">
                        <div><dt>Name</dt><dd>{clan?.name ?? "-"}</dd></div>
                        <div><dt>Clan Rank</dt><dd>{clan?.clanRank || "-"}</dd></div>
                        <div><dt>Description</dt><dd>{clan?.description || "-"}</dd></div>
                        <div><dt>Established since</dt><dd>{establishDate}</dd></div>
                    </dl>

                    <div className="button-row">
                        {isLeader
                            ? (
                                <button type="button" onClick={handleDisband} disabled={actionPending}>
                                    {isActionActive("disband") ? "Disbanding..." : "Disband Clan"}
                                </button>
                            )
                            : (
                                <button type="button" onClick={handleLeave} disabled={actionPending}>
                                    {isActionActive("leave") ? "Leaving..." : "Leave Clan"}
                                </button>
                            )}
                    </div>
                </section>
            )}

            {isLeader && (
                <section className="panel" aria-labelledby="pending-heading">
                    <h2 id="pending-heading">Pending Join Requests</h2>

                    {pendingQuery.loading && (
                        <p className="status-message" role="status">Loading requests...</p>
                    )}
                    {pendingQuery.error && (
                        <ErrorMessage error={pendingQuery.error.message} />
                    )}
                    {!pendingQuery.loading && !pendingQuery.error && pendingRequests.length === 0 && (
                        <p className="status-message">No pending join requests.</p>
                    )}
                    {!pendingQuery.loading && !pendingQuery.error && pendingRequests.length > 0 && (
                        <ul className="list">
                            {pendingRequests.map((request) => (
                                <li key={request.id} className="list-row">
                                    <span>
                                        <strong>{request.memberName}</strong>
                                        <span className="muted"> &middot; {request.duelRank || "Unranked"}</span>
                                    </span>
                                    <div className="list-row__actions">
                                        <button
                                            type="button"
                                            onClick={() => handleAccept(request)}
                                            disabled={actionPending}
                                            aria-label={`Accept ${request.memberName}'s join request`}
                                        >
                                            {isActionActive("accept", request.memberId) ? "Accepting..." : "Accept"}
                                        </button>
                                        <button
                                            type="button"
                                            onClick={() => handleReject(request)}
                                            disabled={actionPending}
                                            aria-label={`Reject ${request.memberName}'s join request`}
                                        >
                                            {isActionActive("reject", request.memberId) ? "Rejecting..." : "Reject"}
                                        </button>
                                    </div>
                                </li>
                            ))}
                        </ul>
                    )}
                </section>
            )}

            <section className="panel" aria-labelledby="roster-heading">
                <h2 id="roster-heading">Clan Member List</h2>

                {rosterQuery.loading && (
                    <p className="status-message" role="status">Loading members...</p>
                )}
                {rosterQuery.error && (
                    <ErrorMessage error={rosterQuery.error.message} />
                )}
                {!rosterQuery.loading && !rosterQuery.error && roster.length === 0 && (
                    <p className="status-message">No clan members found.</p>
                )}
                {!rosterQuery.loading && !rosterQuery.error && roster.length > 0 && (
                    <ul className="list">
                        {roster.map((member) => {
                            const isSelf = member.id === user?.id
                            const canManage = isLeader && !isSelf && member.clanRole !== "Leader"

                            return (
                                <li key={member.id} className="list-row">
                                    <span>
                                        <strong>{member.name}</strong>
                                        {isSelf && <span className="muted"> (you)</span>}
                                        <span className={`role-badge ${member.clanRole === "Leader" ? "role-badge--leader" : ""}`.trim()}>
                                            {member.clanRole || "Militia"}
                                        </span>
                                    </span>

                                    {canManage && (
                                        <div className="list-row__actions">
                                            <button
                                                type="button"
                                                onClick={() => handleTransfer(member)}
                                                disabled={actionPending}
                                                aria-label={`Make ${member.name} the clan leader`}
                                            >
                                                {isActionActive("transfer", member.id) ? "Transferring..." : "Make leader"}
                                            </button>
                                            <button
                                                type="button"
                                                onClick={() => handleKick(member)}
                                                disabled={actionPending}
                                                aria-label={`Remove ${member.name} from the clan`}
                                            >
                                                {isActionActive("kick", member.id) ? "Removing..." : "Kick"}
                                            </button>
                                        </div>
                                    )}
                                </li>
                            )
                        })}
                    </ul>
                )}
            </section>
        </div>
    )
}

export default ClanManage
