import { useMemo, useState } from "react"
import { useNavigate } from "react-router-dom"
import { clansApi } from "../api/clans"
import { membersApi } from "../api/members"
import { useAuth } from "../context/AuthContext"
import { useApiQuery } from "../hooks/useApiQuery"
import { usePageTitle } from "../hooks/usePageTitle"
import { formatDate } from "../utils/formatDate"
import { SearchBar } from "../components/SearchBar"
import { ErrorMessage } from "../components/ErrorMessage"
import "../global.css"
import "./pages-css/Clan.css"

const Clan = () => {
    const navigate = useNavigate()
    const [searchValue, setSearchValue] = useState("")
    const [selectedClan, setSelectedClan] = useState(null)

    const { user, isLoggedIn } = useAuth()

    usePageTitle("Clans")

    const { data, error, loading } = useApiQuery(
        async ({ signal }) => {
            const [clans, members] = await Promise.all([
                clansApi.list({}, { signal }),
                membersApi.list({}, { signal }),
            ])

            return { clans, members }
        },
        { deps: [] }
    )

    const clans = useMemo(() => data?.clans ?? [], [data])
    const clanMembers = useMemo(() => data?.members ?? [], [data])

    const filteredClans = useMemo(() => {
        const query = searchValue.trim().toLowerCase()

        return clans.filter((clan) => {
            return clan.name?.toLowerCase().includes(query)
        })
    }, [clans, searchValue])

    const membersInClan = useMemo(() => {
        return selectedClan
            ? clanMembers.filter((member) => member.clanId === selectedClan.id)
            : []
    }, [clanMembers, selectedClan])

    const isUserHasClan = isLoggedIn && user?.clanId != null

    return (
        <div>
            <header className="welcome-text">
                <h1 >Clan</h1>
            </header>
            <h1 style={{ fontFamily: "serif", color: "white", fontSize: "medium", marginTop: "20px" }}>
                Here you can find any member of our Community use our search tool</h1>
            <div className="clan">
                <SearchBar label="Find Clan :" value={searchValue} onChange={setSearchValue} />
                {isLoggedIn && (
                    isUserHasClan
                        ? <button onClick={() => navigate("/clan/manage")}>Manage Your Clan</button>
                        : <button onClick={() => navigate("/clan/create")}>Create New Clan</button>
                )}
            </div>
            {loading && <p>Loading clans...</p>}
            {error && <ErrorMessage error={error.message} />}
            <ClanList clans={filteredClans} setSelectedClan={setSelectedClan} />
            <ClanDetail selectedClan={selectedClan} />
            <ClanMembers clanMembers={membersInClan} selectedClan={selectedClan} />
        </div>
    )
}

const ClanList = ({ clans, setSelectedClan }) => {
    return (
        <div className="clan-list">
            <h2>Clan List</h2>
            <ol>
                {clans.map((c) => (
                    <li onClick={() => setSelectedClan(c)} key={c.id}>{c.name}</li>
                ))}
            </ol>
        </div>
    )
}

const ClanDetail = ({ selectedClan }) => {
    if (!selectedClan)
        return (
            <div className="clan-detail">
                <h2>Clan Detail</h2>
                <ul>
                    <li>Name: </li>
                    <li>Clan Rank: </li>
                    <li>Description: </li>
                    <li>Establish since: </li>
                </ul>
            </div>
        )

    const joinDate = formatDate(selectedClan.createAt)

    return (
        <div className="clan-detail">
            <h2>Clan Detail</h2>
            <ul>
                <li>Name: {selectedClan.name ?? "-"}</li>
                <li>Clan Rank: {selectedClan.clanRank ?? "-"}</li>
                <li>Description: {selectedClan.description ?? "-"}</li>
                <li>Establish since: {joinDate ?? "-"}</li>
            </ul>
            <button>Send Join Request</button>
        </div>
    )
}

const ClanMembers = ({ clanMembers, selectedClan }) => {

    if (!selectedClan)
        return (
            <div className="clan-members">
                <h2>Clan Members</h2>
                <ol>
                    <li> - </li>
                </ol>
            </div>
        )

    return (
        <div className="clan-members">
            <h2>Clan Members</h2>
            <ol>
                {clanMembers.map((c) => (
                    <li key={c.id}>{c.name}</li>
                ))}
            </ol>
        </div>
    )
}

export default Clan
