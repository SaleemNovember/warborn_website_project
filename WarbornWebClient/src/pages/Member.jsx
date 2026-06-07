import React, { useState, useEffect } from "react"
import { getMembers } from "../services/api"
import { useAuth } from "../context/AuthContext"
import "../global.css"
import "./Member.css"

const Member = () => {

    const [members, setMembers] = useState([])
    const [error, setError] = useState("")
    const [loading, setLoading] = useState(false)
    const [searchVaule, setSearchValue] = useState("")
    const [selectedMember, setSelectedMember] = useState(null)
    
    const filteredMembers = members.filter((m) => {
        return m.name.toLowerCase().includes(searchVaule.toLowerCase())
    })

    useEffect(() => {
        const fetchMembers = async () => {
            try {
                const data = await getMembers()
                setMembers(data)
            } catch (err) {
                setError(err.message)
            } finally {
                setLoading(false)
            }
        }
        fetchMembers()
    }, [])

    return (
        <div>
            <header className="welcome-text">
                <h1 >Member</h1>
            </header>
            <h1 style={{ fontFamily: "serif", color: "white", fontSize: "medium", marginTop: "20px" }}>
                Here you can find any member of our Community use our search tool</h1>
            <div className="member">
                <SearchBar searchVaule={searchVaule} setSearchValue={setSearchValue} />
            </div>
            <MemberList members={filteredMembers} setSelectedMember={setSelectedMember} />
            <MemberDetail selectedMember={selectedMember} />
        </div>
    )
}

const SearchBar = ({ searchVaule, setSearchValue }) => {

    return (
        <div>
            <span>Find Member : </span>
            <input type="text" value={searchVaule} onChange={(e) => setSearchValue(e.target.value)}></input>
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

    const joinDate = new Date(selectedMember.createAt).toLocaleDateString("en-GB")

    return (
        <div className="memberDetail">
            <h2>Member Detail</h2>
            <ul>
                <li>Name: {selectedMember.name ? selectedMember.name : "-"}</li>
                <li>Duel Rank: {selectedMember.duelRank ? selectedMember.duelRank : "-"} </li>
                <li>Clan: {selectedMember.clan ? selectedMember.clan : "-"}</li>
                <li>Clan Rank: {selectedMember.clanRank ? selectedMember.clanRank : "-"} </li>
                <li>Member since: {joinDate ? joinDate : "-"}</li>
            </ul>
        </div>
    )
}

export default Member