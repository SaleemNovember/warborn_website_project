import React, { useState, useEffect } from "react"
import { useNavigate } from "react-router-dom"
import { getClans, getMembers } from "../services/api"
import { useAuth } from "../context/AuthContext"
import "../global.css"
import "./Clan.css"

const Clan = () => {

    const navigate = useNavigate()
    const [clans, setClans] = useState([])
    const [clanMembers, setClanMembers] = useState([])
    const [error, setError] = useState("")
    const [loading, setLoading] = useState(false)
    const [searchVaule, setSearchValue] = useState("")
    const [selectedClan, setSelectedClan] = useState(null)

    const { user, isLoggedIn, logout } = useAuth()

    const filteredClans = clans.filter((c) => {
        return c.name.toLowerCase().includes(searchVaule.toLowerCase())
    })

    const membersInClan = selectedClan
        ? clanMembers.filter(m => m.clanId === selectedClan.id)
        : []

    const isUserHasClan = isLoggedIn && user.clanId != null

    useEffect(() => {
        const fetchClans = async () => {
            try {
                const data = await getClans()
                setClans(data)
            } catch (err) {
                setError(err.message)
            } finally {
                setLoading(false)
            }
        }
        fetchClans()
    }, [])

    useEffect(() => {
        const fetchClanMembers = async () => {
            try {
                const data = await getMembers()
                setClanMembers(data)
            } catch (err) {
                setError(err.message)
            } finally {
                setLoading(false)
            }
        }
        fetchClanMembers()
    }, [])

    return (
        <div>
            <header className="welcome-text">
                <h1 >Clan</h1>
            </header>
            <h1 style={{ fontFamily: "serif", color: "white", fontSize: "medium", marginTop: "20px" }}>
                Here you can find any member of our Community use our search tool</h1>
            <div className="clan">
                <SearchBar searchVaule={searchVaule} setSearchValue={setSearchValue} />
                {isLoggedIn && (
                    isUserHasClan
                        ? <button>Manage Your Clan</button>
                        : <button onClick={() => navigate("/clan/create")}>Create New Clan</button>
                )}
            </div>
            <ClanList clans={filteredClans} setSelectedClan={setSelectedClan} />
            <ClanDetail selectedClan={selectedClan} />
            <ClanMembers clanMembers={membersInClan} selectedClan={selectedClan} />
        </div>
    )
}

const SearchBar = ({ searchVaule, setSearchValue }) => {

    return (
        <div>
            <span >Find Clan : </span>
            <input style={{ marginRight: "20px" }} type="text" value={searchVaule} onChange={(e) => setSearchValue(e.target.value)}></input>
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

    const joinDate = new Date(selectedClan.createAt).toLocaleDateString("en-GB")

    return (
        <div className="clan-detail">
            <h2>Clan Detail</h2>
            <ul>
                <li>Name: {selectedClan.name ? selectedClan.name : "-"}</li>
                <li>Clan Rank: {selectedClan.clanRank ? selectedClan.clanRank : "-"}</li>
                <li>Description: {selectedClan.description ? selectedClan.description : "-"}</li>
                <li>Establish since: {joinDate ? joinDate : "-"}</li>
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