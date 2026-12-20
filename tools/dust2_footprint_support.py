"""Nine-point player-footprint support probes against a GoldSrc render BSP."""
def render_contents_with_normal(point, planes, nodes, leaves, root):
    node = root
    depth = 0
    while node >= 0:
        if depth > 128:
            raise ValueError("Render-BSP footprint probe exceeded safe depth")
        plane_index, front, back, *_ = nodes[node]
        nx, ny, nz, distance, _ = planes[plane_index]
        side = point[0] * nx + point[1] * ny + point[2] * nz - distance
        child = front if side >= 0 else back
        if child < 0:
            contents = leaves[-1 - child][0]
            if contents == -2:
                sign = -1.0 if side >= 0 else 1.0
                return contents, (sign * nx, sign * ny, sign * nz)
            return contents, None
        node = child
        depth += 1
    return node, None


def point_has_upward_support(x, y, expected_z, planes, nodes, leaves, root,
                             max_deviation=18, normal_z_min=0.55):
    for deviation in range(max_deviation, -max_deviation - 1, -1):
        surface_z = expected_z + deviation
        upper_contents, _ = render_contents_with_normal(
            (x, y, surface_z + 1), planes, nodes, leaves, root)
        lower_contents, normal = render_contents_with_normal(
            (x, y, surface_z - 1), planes, nodes, leaves, root)
        if (upper_contents != -2 and lower_contents == -2 and normal is not None
                and normal[2] >= normal_z_min):
            return {"vertical_deviation_gu": deviation,
                    "support_normal": [round(value, 5) for value in normal]}
    return None


def standing_hull_footprint_support(surface_center, planes, nodes, leaves, point_root,
                                    radius=15, max_deviation=18, normal_z_min=0.55):
    offsets = ((0, 0), (radius, 0), (-radius, 0), (0, radius), (0, -radius),
               (radius, radius), (radius, -radius), (-radius, radius), (-radius, -radius))
    support_points = []
    for dx, dy in offsets:
        support = point_has_upward_support(surface_center[0] + dx, surface_center[1] + dy,
                                           surface_center[2], planes, nodes, leaves,
                                           point_root, max_deviation, normal_z_min)
        if support is not None:
            support_points.append({"offset_xy_gu": [dx, dy], **support})
    deviations = [abs(item["vertical_deviation_gu"]) for item in support_points]
    normals = [item["support_normal"][2] for item in support_points]
    return {"supported": len(support_points) == len(offsets),
            "supported_point_count": len(support_points), "sample_point_count": len(offsets),
            "max_abs_vertical_deviation_gu": max(deviations) if deviations else None,
            "minimum_support_normal_z": min(normals) if normals else None}
