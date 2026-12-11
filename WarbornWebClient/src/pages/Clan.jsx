import { useMemo, useRef, useState } from "react"
import { useNavigate } from "react-router-dom"
import { clansApi } from "../api/clans"
import { ErrorMessage } from "../components/ErrorMessage"
import { SearchBar } from "../components/SearchBar"
import { useAuth } from "../context/AuthContext"
import { useApiQuery } from "../hooks/useApiQuery"
import { useAsyncAction } from "../hooks/useAsyncAction"
import { usePageTitle } from "../hooks/usePageTitle"
import { formatDate } from "../utils/formatDate"
import "../global.css"

const Clan = () => {
    const navigate = useNavigate()
    const { user, isLoggedIn, token, refreshUser } = useAuth()
    const [searchValue, setSearchValue] = useState("")
    const [selectedClan, setSelectedClan] = useState(null)
    const [pendingClanIds, setPendingClanIds] = useState({})
    const [joinNotice, setJoinNotice] = useState(null)
    const joinTargetRef = useRef(null)

    usePageTitle("Clans")

    const { data, error, loading } = useApiQuery(
        ({ signal }) => clansApi.list({}, { signal }),
        { deps: [] }
    )

    const {
        data: clanMembers,
        error: membersError,
        loading: membersLoading,
    } = useApiQuery(
        ({ signal }) => clansApi.getMembers(selectedClan.id, { signal }),
        { deps: [selectedClan?.id], enabled: Boolean(selectedClan) }
    )

    const {
        error: joinError,
        pending: joining,
        run: submitJoin,
        reset: resetJoinError,
    } = useAsyncAction(
        (clanId) => clansApi.join(token, clanId),
        {
            onSuccess: () => {
                const clanId = joinTargetRef.current

                if (clanId == null) return

                setPendingClanIds((previous) => ({ ...previous, [clanId]: true }))
                setJoinNotice({
                    clanId,
                    message: "Join request sent. A clan leader will review it.",
                })
            },
            onError: (actionError) => {
                const message = actionError?.message?.toLowerCase() ?? ""
                const clanId = joinTargetRef.current

                if (clanId != null && message.includes("pending")) {
                    setPendingClanIds((previous) => ({ ...previous, [clanId]: true }))
                }

                if (message.includes("already in a clan")) {
                    refreshUser().catch(() => {})
                }
            },
        }
    )

    const clans = useMemo(() => data ?? [], [data])

    const filteredClans = useMemo(() => {
        const query = searchValue.trim().toLowerCase()

        if (!query) return clans

        return clans.filter((clan) => {
            return clan.name?.toLowerCase().includes(query)
        })
    }, [clans, searchValue])

    const handleSelectClan = (clan) => {
        setSelectedClan(clan)
        setJoinNotice(null)
        resetJoinError()
    }

    const handleJoin = () => {
        if (!selectedClan) return

        if (!isLoggedIn) {
            navigate("/#login-section", { state: { from: "/clan" } })
            return
        }

        joinTargetRef.current = selectedClan.id
        setJoinNotice(null)
        submitJoin(selectedClan.id)
    }

    const isUserHasClan = isLoggedIn && user?.clanId != null
    const isMemberOfSelected = Boolean(selectedClan && user?.clanId === selectedClan.id)
    const isInAnotherClan = Boolean(
        user?.clanId != null && selectedClan && user.clanId !== selectedClan.id
    )
    const isPending = Boolean(selectedClan && pendingClanIds[selectedClan.id])
    const selectedJoinNotice = joinNotice && joinNotice.clanId === selectedClan?.id
        ? joinNotice.message
        : ""

    return (
        <div>
            <header className="welcome-text">
                <h1>Clan</h1>
            </header>
            <p className="page-intro">
                Find a clan, review its members, and request to join.
            </p>

            <section className="panel toolbar" aria-label="Clan tools">
                <SearchBar label="Find Clan:" value={searchValue} onChange={setSearchValue} />
                {isLoggedIn && (
                    isUserHasClan
                        ? <button type="button" onClick={() => navigate("/clan/manage")}>Manage Your Clan</button>
                        : <button type="button" onClick={() => navigate("/clan/create")}>Create New Clan</button>
                )}
            </section>

            {loading && <p className="status-message" role="status">Loading clans...</p>}
            {error && <ErrorMessage error={error.message} />}

            <ClanList
                clans={filteredClans}
                selectedClan={selectedClan}
                onSelect={handleSelectClan}
            />
            <ClanDetail
                selectedClan={selectedClan}
                isLoggedIn={isLoggedIn}
                isMemberOfSelected={isMemberOfSelected}
                isInAnotherClan={isInAnotherClan}
                isPending={isPending}
                joining={joining}
                joinNotice={selectedJoinNotice}
                joinError={joinError}
                onJoin={handleJoin}
            />
            <ClanMembers
                selectedClan={selectedClan}
                members={clanMembers ?? []}
                loading={membersLoading}
                error={membersError}
            />
        </div>
    )
}

const ClanList = ({ clans, selectedClan, onSelect }) => {
    return (
        <section className="panel" aria-labelledby="clan-list-heading">
            <h2 id="clan-list-heading">Clan List</h2>

            {clans.length === 0
                ? <p className="status-message">No clans found.</p>
                : (
                    <ul className="list">
                        {clans.map((clan) => {
                            const isSelected = selectedClan?.id === clan.id

                            return (
                                <li key={clan.id}>
                                    <button
                                        type="button"
                                        className="list__button"
                                        aria-pressed={isSelected}
                                        onClick={() => onSelect(clan)}
                                    >
                                        {clan.name}
                                    </button>
                                </li>
                            )
                        })}
                    </ul>
                )}
        </section>
    )
}

const ClanDetail = ({
    selectedClan,
    isLoggedIn,
    isMemberOfSelected,
    isInAnotherClan,
    isPending,
    joining,
    joinNotice,
    joinError,
    onJoin,
}) => {
    if (!selectedClan) {
        return (
            <section className="panel" aria-labelledby="clan-detail-heading">
                <h2 id="clan-detail-heading">Clan Detail</h2>
                <p className="status-message">
                    Select a clan from the list to see its details.
                </p>
            </section>
        )
    }

    const establishDate = formatDate(selectedClan.createAt)

    let joinControl

    if (!isLoggedIn) {
        joinControl = (
            <button type="button" onClick={onJoin}>
                Log in to send a join request
            </button>
        )
    } else if (isMemberOfSelected) {
        joinControl = <button type="button" disabled>You are a member of this clan</button>
    } else if (isInAnotherClan) {
        joinControl = <button type="button" disabled>Leave your current clan first</button>
    } else if (isPending) {
        joinControl = <button type="button" disabled>Join request pending</button>
    } else {
        joinControl = (
            <button
                type="button"
                onClick={onJoin}
                disabled={joining}
                aria-busy={joining}
            >
                {joining ? "Sending request..." : "Send Join Request"}
            </button>
        )
    }

    return (
        <section className="panel" aria-labelledby="clan-detail-heading">
            <h2 id="clan-detail-heading">Clan Detail</h2>
            <dl className="detail-list">
                <div><dt>Name</dt><dd>{selectedClan.name ?? "-"}</dd></div>
                <div><dt>Clan Rank</dt><dd>{selectedClan.clanRank || "-"}</dd></div>
                <div><dt>Description</dt><dd>{selectedClan.description || "-"}</dd></div>
                <div><dt>Established since</dt><dd>{establishDate}</dd></div>
            </dl>

            {joinNotice && <p className="form-success" role="status">{joinNotice}</p>}
            <ErrorMessage error={joinError?.message} />

            <div className="button-row">
                {joinControl}
            </div>
        </section>
    )
}

const ClanMembers = ({ selectedClan, members, loading, error }) => {
    return (
        <section className="panel" aria-labelledby="clan-members-heading" aria-busy={loading}>
            <h2 id="clan-members-heading">Clan Members</h2>

            {!selectedClan && (
                <p className="status-message">Select a clan to see its members.</p>
            )}
            {selectedClan && loading && (
                <p className="status-message" role="status">Loading clan members...</p>
            )}
            {selectedClan && !loading && error && (
                <ErrorMessage error={error.message} />
            )}
            {selectedClan && !loading && !error && members.length === 0 && (
                <p className="status-message">No members found.</p>
            )}
            {selectedClan && !loading && !error && members.length > 0 && (
                <ul className="list">
                    {members.map((member) => (
                        <li key={member.id} className="list-row">
                            <span>{member.name}</span>
                            <span className={`role-badge ${member.clanRole === "Leader" ? "role-badge--leader" : ""}`.trim()}>
                                {member.clanRole || "Militia"}
                            </span>
                        </li>
                    ))}
                </ul>
            )}
        </section>
    )
}

export default Clan
