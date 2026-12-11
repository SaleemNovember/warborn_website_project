import { useState, useEffect } from "react"
import { useNavigate } from "react-router-dom"
import { getClanById, disbandClan, getMembers } from "../services/api"
import { useAuth } from "../context/AuthContext"
import "../global.css"
import "./pages-css/ClanManage.css"

const ClanManage = () => {

    const [userClan, setUserClan] = useState()
    const [members, setMembers] = useState([])
    const { token, user, updateUser } = useAuth()
    const navigate = useNavigate()

    const clanMembers = user.clanId
        ? members.filter(m => m.clanId === user.clanId)
        : []

    useEffect(() => {
        const fetchUserClan = async () => {
            try {
                const data = await getClanById(user.clanId)
                setUserClan(data)
            } catch (err) {
                console.error(err)
            }
        }
        fetchUserClan()
    }, [user.clanId])

    useEffect(() => {
        const fetchMembers = async () => {
            try {
                const data = await getMembers()
                setMembers(data)
            } catch (err) {
                console.error(err)
            }
        }
        fetchMembers()
    }, [])

    const handleDisbandClan = async () => {
         console.log("disband clicked", user.clanRole, user.clanId)
        if (user.clanRole != "Leader")
            return

        const confirmed = window.confirm("Are you sure you want to disband your clan? All remaining members will be removed.")

        if (!confirmed)
            return

        try {
            await disbandClan(token, user.clanId)
            updateUser({ clanId: null, clanName: null, clanRole: null })
            navigate("/clan")
        } catch (err) {
            console.error(err)
        }
    }

    const establishDate = new Date(userClan?.createAt).toLocaleDateString("en-Gb")

    return (
        <div>
            <header className="welcome-text">
                <h1 >{userClan?.name}</h1>
            </header>
            <div className="clan-detail">
                <h2>Clan Detail</h2>
                <ul>
                    <li>Name: {userClan?.name} </li>
                    <li>Clan Rank: {userClan?.clanRank}</li>
                    <li>Description: {userClan?.description}</li>
                    <li>Established since: {establishDate}</li>
                </ul>
                <button onClick={handleDisbandClan}>Disband</button>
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