import { useMemo, useState } from "react"
import { membersApi } from "../api/members"
import { ErrorMessage } from "../components/ErrorMessage"
import { SearchBar } from "../components/SearchBar"
import { useApiQuery } from "../hooks/useApiQuery"
import { usePageTitle } from "../hooks/usePageTitle"
import { formatDate } from "../utils/formatDate"
import "../global.css"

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

        if (!query) return members

        return members.filter((member) => {
            return member.name?.toLowerCase().includes(query)
        })
    }, [members, searchValue])

    return (
        <div>
            <header className="welcome-text">
                <h1>Member</h1>
            </header>
            <p className="page-intro">
                Here you can find any member of our community. Use the search tool to filter the list.
            </p>

            <section className="panel toolbar" aria-label="Member search">
                <SearchBar label="Find Member:" value={searchValue} onChange={setSearchValue} />
            </section>

            {loading && <p className="status-message" role="status">Loading members...</p>}
            {error && <ErrorMessage error={error.message} />}

            <MemberList
                members={filteredMembers}
                selectedMember={selectedMember}
                setSelectedMember={setSelectedMember}
            />
            <MemberDetail selectedMember={selectedMember} />
        </div>
    )
}

const MemberList = ({ members, selectedMember, setSelectedMember }) => {
    return (
        <section className="panel" aria-labelledby="member-list-heading">
            <h2 id="member-list-heading">Member List</h2>

            {members.length === 0
                ? <p className="status-message">No members found.</p>
                : (
                    <ul className="list">
                        {members.map((member) => {
                            const isSelected = selectedMember?.id === member.id

                            return (
                                <li key={member.id}>
                                    <button
                                        type="button"
                                        className="list__button"
                                        aria-pressed={isSelected}
                                        onClick={() => setSelectedMember(member)}
                                    >
                                        {member.name}
                                    </button>
                                </li>
                            )
                        })}
                    </ul>
                )}
        </section>
    )
}

const MemberDetail = ({ selectedMember }) => {
    if (!selectedMember) {
        return (
            <section className="panel" aria-labelledby="member-detail-heading">
                <h2 id="member-detail-heading">Member Detail</h2>
                <p className="status-message">
                    Select a member from the list to see their details.
                </p>
            </section>
        )
    }

    const joinDate = formatDate(selectedMember.createAt)

    return (
        <section className="panel" aria-labelledby="member-detail-heading">
            <h2 id="member-detail-heading">Member Detail</h2>
            <dl className="detail-list">
                <div><dt>Name</dt><dd>{selectedMember.name ?? "-"}</dd></div>
                <div><dt>Duel Rank</dt><dd>{selectedMember.duelRank ?? "-"}</dd></div>
                <div><dt>Clan</dt><dd>{selectedMember.clanName ?? "-"}</dd></div>
                <div><dt>Clan Role</dt><dd>{selectedMember.clanRole || "-"}</dd></div>
                <div><dt>Member since</dt><dd>{joinDate}</dd></div>
            </dl>
        </section>
    )
}

export default Member
