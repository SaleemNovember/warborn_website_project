import { Navigate, useNavigate } from "react-router-dom"
import { clansApi } from "../api/clans"
import { membersApi } from "../api/members"
import { useAuth } from "../context/AuthContext"
import { useApiQuery } from "../hooks/useApiQuery"
import { useAsyncAction } from "../hooks/useAsyncAction"
import { usePageTitle } from "../hooks/usePageTitle"
import { formatDate } from "../utils/formatDate"
import { ErrorMessage } from "../components/ErrorMessage"
import "../global.css"
import "./pages-css/ClanManage.css"

const ClanManage = () => {
    const { token, user, updateUser } = useAuth()
    const navigate = useNavigate()
    const clanId = user?.clanId ?? null

    usePageTitle("Manage clan")

    const {
        data: clan,
        error: clanError,
        loading: clanLoading,
    } = useApiQuery(
        ({ signal }) => clansApi.getById(clanId, { signal }),
        { deps: [clanId], enabled: Boolean(clanId) }
    )

    const {
        data: membersData,
        error: membersError,
        loading: membersLoading,
    } = useApiQuery(
        ({ signal }) => membersApi.list({}, { signal }),
        { deps: [clanId], enabled: Boolean(clanId) }
    )

    const {
        error: disbandError,
        pending: disbanding,
        run: disbandClan,
    } = useAsyncAction(
        () => clansApi.disband(token, clanId),
        {
            onSuccess: () => {
                updateUser({ clanId: null, clanName: null, clanRole: null })
                navigate("/clan")
            },
        }
    )

    if (!clanId) {
        return <Navigate to="/clan" replace />
    }

    const clanMembers = (membersData ?? []).filter((member) => member.clanId === clanId)

    const handleDisbandClan = () => {
        if (user?.clanRole !== "Leader") return

        const confirmed = window.confirm("Are you sure you want to disband your clan? All remaining members will be removed.")

        if (!confirmed) return

        disbandClan()
    }

    const establishDate = formatDate(clan?.createAt)
    const loading = clanLoading || membersLoading
    const error = clanError || membersError

    return (
        <div>
            <header className="welcome-text">
                <h1 >{clan?.name}</h1>
            </header>
            {loading && <p>Loading clan...</p>}
            {error && <ErrorMessage error={error.message} />}
            <div className="clan-detail">
                <h2>Clan Detail</h2>
                <ul>
                    <li>Name: {clan?.name} </li>
                    <li>Clan Rank: {clan?.clanRank}</li>
                    <li>Description: {clan?.description}</li>
                    <li>Established since: {establishDate}</li>
                </ul>
                <ErrorMessage error={disbandError?.message} />
                <button onClick={handleDisbandClan} disabled={disbanding}>
                    {disbanding ? "Disbanding..." : "Disband"}
                </button>
            </div>
            <div className="clan-member-list">
                <h2>Clan Member List</h2>
                <ol>
                    {clanMembers.map((m) => (
                        <li key={m.id}>{m.name}</li>
                    ))}
                </ol>
            </div>
        </div>
    )
}

export default ClanManage
