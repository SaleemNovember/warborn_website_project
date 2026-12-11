import { useMemo, useState } from "react"
import { membersApi } from "../api/members"
import { useApiQuery } from "../hooks/useApiQuery"
import { usePageTitle } from "../hooks/usePageTitle"
import { formatDate } from "../utils/formatDate"
import { SearchBar } from "../components/SearchBar"
import { ErrorMessage } from "../components/ErrorMessage"
import "../global.css"
import "./pages-css/Member.css"

const Member = () => {
    const [searchValue, setSearchValue] = useState("")
    const [selectedMember, setSelectedMember] = useState(null)

    usePageTitle("Members")

    const { data, error, loading } = useApiQuery(
        ({ signal }) => membersApi.list({}, { signal }),
        { deps: [] }
    )

    const members = useMemo(() => data ?? [], [data])

    const filteredMembers = useMemo(() => {
        const query = searchValue.trim().toLowerCase()

        return members.filter((member) => {
            return member.name?.toLowerCase().includes(query)
        })
    }, [members, searchValue])

    return (
        <div>
            <header className="welcome-text">
                <h1 >Member</h1>
            </header>
            <h1 style={{ fontFamily: "serif", color: "white", fontSize: "medium", marginTop: "20px" }}>
                Here you can find any member of our Community use our search tool</h1>
            <div className="member">
                <SearchBar label="Find Member :" value={searchValue} onChange={setSearchValue} />
            </div>
            {loading && <p>Loading members...</p>}
            {error && <ErrorMessage error={error.message} />}
            <MemberList members={filteredMembers} setSelectedMember={setSelectedMember} />
            <MemberDetail selectedMember={selectedMember} />
        </div>
    )
}

const MemberList = ({ members, setSelectedMember }) => {

    return (
        <div className="memberList">
            <h2>Member List</h2>
            <ol>
                {members.map((m) => (
                    <li onClick={() => setSelectedMember(m)} key={m.id}>{m.name}</li>
                ))}
            </ol>
        </div>
    )
}

const MemberDetail = ({ selectedMember }) => {

    if (!selectedMember)
        return (
            <div className="memberDetail">
                <h2>Member Detail</h2>
                <ul>
                    <li>Name: </li>
                    <li>Duel Rank: </li>
                    <li>Clan: </li>
                    <li>Clan Rank: </li>
                    <li>Member since: </li>
                </ul>
            </div>
        )

    const joinDate = formatDate(selectedMember.createAt)

    return (
        <div className="memberDetail">
            <h2>Member Detail</h2>
            <ul>
                <li>Name: {selectedMember.name ?? "-"}</li>
                <li>Duel Rank: {selectedMember.duelRank ?? "-"} </li>
                <li>Clan: {selectedMember.clanName ?? "-"}</li>
                <li>Clan Role: {selectedMember.clanRole ?? "-"} </li>
                <li>Member since: {joinDate ?? "-"}</li>
            </ul>
        </div>
    )
}

export default Member
