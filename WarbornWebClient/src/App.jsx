import React from "react"
import { BrowserRouter, Routes, Route } from "react-router-dom"
import Navbar from "./components/Navbar"
import Home from "./pages/Home"
import Register from "./pages/Register"
import Member from "./pages/Member"
import Clan from "./pages/Clan"
import Event from "./pages/Event"
import Leaderboard from "./pages/Leaderboard"
import JoinUs from "./pages/JoinUs"
import CreateClan from "./pages/CreateClan"
import ClanManage from "./pages/ClanManage"

const App = () => {
    return (
        <BrowserRouter>
            <Navbar />
            <Routes>
                <Route path="/" element={<Home />} />
                <Route path="/register" element={<Register />} />
                <Route path="/member" element={<Member />} />
                <Route path="/clan" element={<Clan />} />
                <Route path="/clan/create" element={<CreateClan />} />
                <Route path="/clan/manage" element={<ClanManage />} />
                <Route path="/event" element={<Event />} />
                <Route path="/leaderboard" element={<Leaderboard />} />
                <Route path="/joinus" element={<JoinUs />} />
            </Routes>
        </BrowserRouter>
    )
}

export default App